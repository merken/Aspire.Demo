using Infrastructure.SqlServer.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.SqlServer;

public static class ConfigureDI
{
    public static void ConfigureSqlServer(this IServiceCollection services, IConfiguration configuration)
    {
        var config = new SqlServerConfig();
        configuration.Bind(SqlServerConfig.SectionName, config);
        config.Validate();

        services.AddSingleton(config);
        // Register services
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();

        services.AddSqlServer<AppDbContext>(config.ConnectionString);
    }
}