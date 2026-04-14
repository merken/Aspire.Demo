using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.AzureServiceBus;

public static class ConfigureDI
{
    public static IServiceCollection ConfigureAzureServiceBus(this IServiceCollection services,
        IConfiguration configuration)
    {
        var config = new AzureServiceBusOptions();
        configuration.Bind(AzureServiceBusOptions.SectionName, config);
        config.Validate();

        services.AddSingleton(config);
        services.AddSingleton<IBusClient, AzureServiceBusClient>();

        return services;
    }
}
