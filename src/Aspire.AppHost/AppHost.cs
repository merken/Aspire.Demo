using Aspire.AppHost;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.DependencyInjection;
using Projects;

var builder = DistributedApplication.CreateBuilder(args);

string architecture = Environment.GetEnvironmentVariable("ARCHITECTURE") ?? "amd64";
architecture = args.FirstOrDefault(a => a.StartsWith("--ARCHITECTURE="))?.Split('=')[1] ?? architecture;
string sqlContainerArgs = Environment.GetEnvironmentVariable("SQL_CONTAINER_ARGS") ?? "";

var password = ParameterResourceBuilderExtensions.CreateDefaultPasswordParameter(builder, "sapassword");
string passwordValue = await password.GetValueAsync(CancellationToken.None) ??
                       throw new InvalidOperationException("Password parameter is required");
var passwordParam = builder.AddParameter("sqlPassword", passwordValue);
var sql = builder
    .AddSqlServer("sql")
    .WithImageTag("2025-latest")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithHostPort(58143)
    .WithPassword(passwordParam);

if (!string.IsNullOrEmpty(sqlContainerArgs))
    sql.WithContainerRuntimeArgs(sqlContainerArgs);

var sqlDb = sql.AddDatabase("AppDbContext", "AppDbContext");

var insights = builder.AddConnectionString(
    "AppInsights",
    "APPLICATIONINSIGHTS_CONNECTION_STRING");

#pragma warning disable ASPIREINTERACTION001
var serviceBus = builder.AddAzureServiceBus("messaging")
    .RunAsEmulator(c =>
    {
        c.WithLifetime(ContainerLifetime.Session);
        c.WithBindMount("servicebus-data", "/var/opt/mssql/data");
        c.WithConfigurationFile(Path.Combine("Config", "servicebusemulatorconfig.json"));
        c.WithImageTag("latest");
        c.WithHostPort(60001);
        c.WithAnnotation(new EnvironmentCallbackAnnotation((EnvironmentCallbackContext context) =>
        {
            context.EnvironmentVariables.Add("SQL_WAIT_INTERVAL", "0");
            // Link to existing SQL Server instance
            context.EnvironmentVariables.Remove("SQL_SERVER");
            context.EnvironmentVariables.Remove("MSSQL_SA_PASSWORD");
            context.EnvironmentVariables.Add("MSSQL_SA_PASSWORD",
                passwordValue);
            context.EnvironmentVariables.Add("SQL_SERVER",
                $"{sql.Resource.Name}:{sql.Resource.GetEndpoint("tcp").TargetPort}");
        }));
    }).WithUpdateLocationCommand();
#pragma warning restore ASPIREINTERACTION001
var sqlToDelete = builder.Resources.FirstOrDefault(r => r.Name == "messaging-mssql");
if (sqlToDelete != null)
{
    builder.Resources.Remove(sqlToDelete);
}

var storage = builder
    .AddAzureStorage("storage")
    .RunAsEmulator();

var blobs = storage.AddBlobs("blobs");
storage.AddBlobContainer("weather-cache", "weather-cache");

var authApi = builder.AddContainer("authapi", $"merken/sim:{architecture}")
    .WithReference(insights)
    .WithEnvironment("ASPNETCORE_URLS", "http://+:8080")
    .WithEndpoint(5051, 8080, "http", "api");

var weatherApi = builder.AddContainer("weatherapi", $"merken/sim:{architecture}")
    .WithReference(insights)
    .WithEnvironment("ASPNETCORE_URLS", "http://+:8080")
    .WithEndpoint(5052, 8080, "http", "api");

weatherApi
    .WithReference(insights)
    .WaitFor(authApi);

var worker = builder.AddProject<Aspire_Worker>("worker")
    .WithReference(sqlDb)
    .WithEnvironment("SqlServer:ConnectionString", sqlDb)
    .WaitFor(sqlDb);

var api = builder.AddProject<Api>("Api")
    .WithReference(insights)
    .WaitFor(sqlDb)
    .WaitFor(serviceBus)
    .WaitFor(weatherApi)
    .WaitForCompletion(worker)
    .WithReference(serviceBus)
    .WithHttpHealthCheck("/health")
    .WithHttpEndpoint(5050, name: "api");

api
    .WithEnvironment("SqlServer:ConnectionString", sqlDb)
    .WithEnvironment("AzureServiceBus:ConnectionString", serviceBus)
    .WithEnvironment("ServiceBusConnection", serviceBus)
    .WithEnvironment("AzureStorage:ConnectionString", blobs)
    .WithEnvironment("Authentication:BaseUrl", $"{authApi.Resource.GetEndpoint("api")}/")
    .WithEnvironment("WeatherApi:BaseUrl", $"{weatherApi.Resource.GetEndpoint("api")}/")
    .WithEnvironment("ApplicationInsights:ConnectionString",
        insights)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", "http://localhost:19233")
    ;

var functions = builder.AddAzureFunctionsProject<Functions>("Functions")
    .WithReference(insights)
    .WaitFor(serviceBus)
    .WithHostStorage(storage)
    .WaitForCompletion(worker)
    .WithReference(serviceBus)
    .WithEnvironment("ServiceBusConnection", serviceBus)
    .WithEnvironment("SqlServer:ConnectionString", sqlDb)
    .WithEnvironment("ApplicationInsights:ConnectionString",
        insights)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", "http://localhost:19233")
    .WithEnvironment("ASPIRE", "TRUE")
    .WithExternalHttpEndpoints();

builder.Build().Run();