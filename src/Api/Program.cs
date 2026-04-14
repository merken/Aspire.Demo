using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Infrastructure;
using Infrastructure.AzureStorage;
using Infrastructure.SqlServer;
using Infrastructure.Authentication;
using Infrastructure.AzureServiceBus;
using Infrastructure.Resiliency;
using Infrastructure.WeatherApi;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 4;
        opt.Window = TimeSpan.FromSeconds(15);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 1;
    });
});

builder.Services.ConfigureAzureFileStorage(builder.Configuration);
builder.Services.ConfigureAuthentication(builder.Configuration);
builder.Services.ConfigureExpensiveWeatherApi(builder.Configuration);
builder.Services.ConfigureSqlServer(builder.Configuration);
builder.Services.ConfigureAzureServiceBus(builder.Configuration);
builder.Services.ConfigureResilience(builder.Configuration);

builder.AddServiceDefaults();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRateLimiter();

app.MapPost("/auth/login", async (
        HttpContext context,
        IUserRepository userRepository,
        IAuthenticationService authService) =>
    {
        IFormCollection form = await context.Request.ReadFormAsync();

        var username = form["username"].ToString();
        var password = form["password"].ToString();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return Results.BadRequest("Username and password must be provided.");

        var user = await userRepository.GetUserByUsername(username);
        if (user == null) return Results.Unauthorized();

        var request = new LoginRequest(username, password);
        var response = await authService.GetAccessToken(request);
        if (!response.IsSuccess)
            return Results.Unauthorized();

        return Results.Ok(response.AccessToken);
    })
    .WithName("Login");

app.MapGet("/weatherforecast", async (
        string location,
        ILocationRepository locationRepository,
        IStorageService storageService,
        IWeatherService weatherService) =>
    {
        if (string.IsNullOrWhiteSpace(location))
            return Results.BadRequest("Location query parameter must be provided.");

        var locationResult = await locationRepository.GetLocationByName(location);
        if (locationResult == null)
            return Results.NotFound("Location not found");

        // We do not want to call the weather service if the location is not active
        if (!locationResult.IsActive)
            return Results.NotFound($"Location {location} is not active");

        // The weather API is very expensive and we want to avoid unnecessary calls, so we cache the results in blob storage for 1 day. The cache key is the location name and the current date.
        var today = DateTime.UtcNow.Date.ToShortDateString();
        var weatherBlob = await storageService.GetBlob("weather-cache", $"{location}-{today}.json");
        if (weatherBlob != null)
        {
            var cachedWeather = JsonSerializer.Deserialize<WeatherResponse[]>(weatherBlob);
            return Results.Ok(cachedWeather);
        }

        var weather = await weatherService.GetCurrentWeatherForLocation(location);
        if (weather == null)
            return Results.NotFound();

        var weatherJson = JsonSerializer.Serialize(weather);
        await storageService.AddBlob(Encoding.UTF8.GetBytes(weatherJson), "weather-cache", $"{location}-{today}.json");

        return Results.Ok(weather);
    })
    .AddEndpointFilter(async (context, next) =>
    {
        // Only allow authenticated requests
        if (!context.HttpContext.Request.Headers.TryGetValue("Authorization", out var authHeader) ||
            !authHeader.ToString().StartsWith("Bearer "))
        {
            return Results.Unauthorized();
        }

        return await next(context);
    })
    .WithName("GetWeatherForecast");

app.MapGet("/health", async (
        IUserRepository userRepository,
        IAuthenticationService authService,
        IStorageService storageService,
        ILocationRepository locationRepository,
        IBusClient busClient,
        IWeatherService weatherService) =>
    {
        var responses = new List<HealthResponse>();
        responses.Add(new HealthResponse("User", await userRepository.IsHealthy()));
        responses.Add(new HealthResponse("Location", await locationRepository.IsHealthy()));
        responses.Add(new HealthResponse("Auth", await authService.IsHealthy()));
        responses.Add(new HealthResponse("Storage", await storageService.IsHealthy()));
        responses.Add(new HealthResponse("Weather", await weatherService.IsHealthy()));
        responses.Add(new HealthResponse("Bus", await busClient.IsHealthy()));

        if (responses.Any(r => !r.IsHealthy))
            return Results.StatusCode(503);

        return Results.Ok(responses);
    })
    .RequireRateLimiting("fixed")
    .WithName("Health");

app.Run();

public record HealthResponse(string Service, bool IsHealthy);