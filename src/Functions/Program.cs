using Infrastructure.SqlServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Environment = System.Environment;

Console.WriteLine($"Starting Functions");

var hostBuilder = new HostBuilder();
hostBuilder
    .ConfigureFunctionsWebApplication()
    .ConfigureAppConfiguration(configuration => { configuration.SetupLocalConfiguration(); })
    .ConfigureServices((host, services) => { services.ConfigureSqlServer(host.Configuration); });

Console.WriteLine($"Functions Building host");

IHost host = hostBuilder.Build();

Console.WriteLine("Functions are running");
await host.RunAsync();

internal static class FunctionsConfiguration
{
    public static IConfigurationBuilder SetupLocalConfiguration(this IConfigurationBuilder builder)
    {
        builder.AddEnvironmentVariables();
        if (Environment.GetEnvironmentVariable("ASPIRE") != "TRUE")
        {
            builder.AddUserSecrets<Program>();
        }

        return builder;
    }
}