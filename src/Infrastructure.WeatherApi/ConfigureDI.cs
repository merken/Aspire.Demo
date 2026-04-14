using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.WeatherApi;

public static class ConfigureDI
{
    public static void ConfigureExpensiveWeatherApi(this IServiceCollection services, IConfiguration configuration)
    {
        var config = new WeatherApiConfig();
        configuration.Bind(WeatherApiConfig.SectionName, config);
        config.Validate();

        services.AddSingleton(config);
        // Register services
        services.AddScoped<IWeatherService, ExpensiveWeatherApiService>();

        services.AddHttpClient("WeatherApi", (provider, client) =>
        {
            WeatherApiConfig options = provider.GetRequiredService<WeatherApiConfig>();
            client.BaseAddress = new Uri(options.BaseUrl);
        });
    }
}