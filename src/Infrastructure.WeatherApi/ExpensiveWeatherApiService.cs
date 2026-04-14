using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Infrastructure.WeatherApi;

public class ExpensiveWeatherApiService(
    IHttpClientFactory httpClientFactory,
    IHttpRetryOperator retryOperator,
    ILogger<ExpensiveWeatherApiService> logger) : IWeatherService
{
    private readonly HttpClient _client = httpClientFactory.CreateClient("WeatherApi");

    public async Task<bool> IsHealthy()
    {
        var response = await _client.GetAsync("/health");
        return response.IsSuccessStatusCode;
    }

    public async Task<WeatherResponse[]?> GetCurrentWeatherForLocation(string location)
    {
        using var scope = logger.BeginScope("Calling Weather API for location {Location}", location);

        HttpResponseMessage response =
            await retryOperator.ExecuteAsync(async (token) =>
                    await _client.GetAsync($"/weather?location={location.ToLower()}", token).ConfigureAwait(false),
                RetryOptions.Default).ConfigureAwait(false) ??
            throw new NullReferenceException(
                $"{nameof(ExpensiveWeatherApiService)} - Failed to call the weather API"
            );
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        logger.LogInformation("Successfully retrieved weather information for location {Location}", location);

        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<WeatherResponse[]>(content, JsonSerializerOptions.Web);
    }
}