using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Authentication;

public static class ConfigureDI
{
    public static void ConfigureAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var config = new AuthenticationConfig();
        configuration.Bind(AuthenticationConfig.SectionName, config);
        config.Validate();

        services.AddSingleton(config);
        // Register services
        services.AddScoped<IAuthenticationService, AuthenticationApiService>();

        services.AddHttpClient("AuthenticationApi", (provider, client) =>
        {
            AuthenticationConfig options = provider.GetRequiredService<AuthenticationConfig>();
            client.BaseAddress = new Uri(options.BaseUrl);
        });
    }
}