using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Resiliency;

public static class ConfigureDI
{
    public static IServiceCollection ConfigureResilience(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IHttpRetryOperator, PollyRetryOperator>();

        return services;
    }
}