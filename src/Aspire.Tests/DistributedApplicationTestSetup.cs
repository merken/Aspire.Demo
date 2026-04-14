// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Aspire.Hosting.Azure;
using Aspire.Hosting.Testing;
using Aspire.Tests.Drivers;
using Aspire.Tests.Infrastructure;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using Infrastructure.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

[assembly: DoNotParallelize()]

namespace Aspire.Tests;

[TestClass]
[TestCategory("AspireTests")]
public class DistributedApplicationTestSetup : IDisposable
{
    public static TimeSpan MaxTimeForTest = TimeSpan.FromMinutes(10);
    public static FunctionDriver FunctionDriver { get; private set; }
    public static ApiDriver ApiDriver { get; private set; }
    public static ServiceBusDriver ServiceBusDriver { get; private set; }
    public static StorageDriver StorageDriver { get; private set; }
    public static DatabaseDriver DatabaseDriver { get; private set; }
    public static FakeLogCollector FakeLogCollector { get; private set; }
    public static DistributedApplication? App { get; set; }

    [AssemblyInitialize]
    public static async Task Initialize(TestContext context)
    {
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Aspire_AppHost>(args: [
                "--ARCHITECTURE=arm64",
            ]);

        builder.Services
            .AddLogging(logging =>
                logging
                    .AddSimpleConsole()
                    .AddSystemdConsole()
                    .SetMinimumLevel(LogLevel.Debug)
                    .AddFakeLogging()
            );

        // This ensures the original ports are not overridden
        builder.Configuration["DcpPublisher:RandomizePorts"] = "false";

        builder.WithContainersLifetime(ContainerLifetime.Session);

        App = await builder.BuildAsync();

        FakeLogCollector = App.Services.GetFakeLogCollector();

        var logger = App.Services.GetRequiredService<ILogger<DistributedApplicationTestSetup>>();

        var azureFunction =
            builder.Resources.FirstOrDefault(s => s.Name == "Functions") as AzureFunctionsProjectResource;
        if (azureFunction == null)
            throw new InvalidOperationException("Azure Functions resource not found in the distributed application");

        var database =
            builder.Resources.FirstOrDefault(s => s.Name == "AppDbContext") as SqlServerDatabaseResource;
        DbContextOptions<AppDbContext> dbContextOptions =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(await database.ConnectionStringExpression.GetValueAsync(default))
                .Options;

        DatabaseDriver = new DatabaseDriver(new AppDbContext(dbContextOptions));

        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(30));
        await App.StartAsync(cts.Token);
        await App.ResourceNotifications.WaitForResourceHealthyAsync(
            "functions",
            cts.Token);

        var functionsHttp = App.CreateHttpClient("functions", "http");
        FunctionDriver = new FunctionDriver(functionsHttp);

        var apiHttp = App.CreateHttpClient("api", "http");
        ApiDriver = new ApiDriver(apiHttp);

        string? serviceBusConnectionString = await App.GetConnectionStringAsync("messaging");
        ServiceBusDriver =
            new ServiceBusDriver(App.ResourceCommands,
                new ServiceBusClient(serviceBusConnectionString));

        string? blobConnectionString = await App.GetConnectionStringAsync("blobs");
        StorageDriver = new StorageDriver(new BlobServiceClient(blobConnectionString));

        // Ensure the Function is ready before running tests
        var retryCount = 0;
        var maxRetries = 35;
        var ready = false;
        while (retryCount < maxRetries)
        {
            try
            {
                var result = await ApiDriver.GetHealth();

                if (result.IsSuccessStatusCode)
                {
                    ready = true;
                    break; // Function is ready
                }

                logger.LogWarning($"Api Resource not ready yet (attempt {retryCount + 1}/{maxRetries})");
            }
            catch (HttpRequestException)
            {
                // Empty exception block to handle transient errors
            }

            retryCount++;
            await Task.Delay(TimeSpan.FromSeconds(10), cts.Token);
        }

        if (!ready)
            throw new InvalidOperationException("Api Resource not ready after maximum retries");
    }

    public static async Task<IEnumerable<string>> WaitForFunctionLogs(CancellationToken token)
    {
        var logs = FakeLogCollector.GetSnapshot(true).Where(x =>
                x.Category == $"Aspire.AppHost.Resources.Functions")
            .Select(s => s.Message)
            .ToList();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            var newLogs = FakeLogCollector.GetSnapshot(true).Where(x =>
                    x.Category == $"Aspire.AppHost.Resources.Functions")
                .Select(s => s.Message).ToList();
            if (!newLogs.Any())
                break;
            logs.AddRange(newLogs);
        }
        return logs;
    }

    public void Dispose()
    {
        App?.StopAsync().GetAwaiter().GetResult();
        GC.SuppressFinalize(this);
    }
}
