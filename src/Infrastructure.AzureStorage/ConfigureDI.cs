using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.AzureStorage;

public static class ConfigureDI
{
    public static IServiceCollection ConfigureAzureFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var config = new AzureStorageOptions();
        configuration.Bind(AzureStorageOptions.SectionName, config);
        config.Validate();

        services.AddSingleton(config);

        services.AddScoped<IStorageService, AzureStorageService>();

        return services;
    }
}