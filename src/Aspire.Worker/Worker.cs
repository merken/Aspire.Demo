using System.Diagnostics;
using Infrastructure.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aspire.Worker;

public class Worker(
    IServiceProvider serviceProvider,
    ILogger<Worker> logger,
    IHostApplicationLifetime hostApplicationLifetime) : BackgroundService
{
    public const string ActivitySourceName = "Migrations";
    private static readonly ActivitySource s_activitySource = new(ActivitySourceName);

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        using var activity = s_activitySource.StartActivity(
            "Running Scripts", ActivityKind.Client);

        try
        {
            using var scope = serviceProvider.CreateScope();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var appDbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            logger.LogInformation($"Running migrations {nameof(appDbContext)}");
            activity.AddEvent(new ActivityEvent($"Running migrations {nameof(appDbContext)}"));
            await RunMigrationAsync(appDbContext, cancellationToken);

            string? connectionString = configuration.GetConnectionString("AppDbContext");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Connection string for App database not found");

            string[] scripts = Directory.GetFiles("Scripts", "*.sql")
                .OrderBy(p => int.Parse(Path.GetFileName(p).Split('.')[0]))
                .ToArray();
            foreach (string script in scripts)
            {
                logger.LogInformation($"Running sql script {script}");
                activity.AddEvent(new ActivityEvent($"Running sql script {script}"));
                await RunScript(connectionString,
                    await File.ReadAllTextAsync(script, cancellationToken), cancellationToken);
            }

            logger.LogInformation($"Running http scripts");
            activity.AddEvent(new ActivityEvent($"Running http scripts"));

            string[] httpScripts = Directory.GetFiles("Scripts", "*.http")
                .OrderBy(p => int.Parse(Path.GetFileName(p).Split('.')[0]))
                .ToArray();
            foreach (string script in httpScripts)
            {
                logger.LogInformation($"Running http script {script}");
                activity.AddEvent(new ActivityEvent($"Running http script {script}"));
                string result = await RunHttpScript(Path.GetFullPath(script), cancellationToken);
                logger.LogInformation($"http script result: {result}");
            }
        }
        catch (Exception ex)
        {
            activity?.AddException(ex);
            throw;
        }

        hostApplicationLifetime.StopApplication();
    }

    private static async Task RunMigrationAsync(
        DbContext dbContext, CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // Run migration in a transaction to avoid partial migration if it fails.
            await dbContext.Database.MigrateAsync(cancellationToken);
        });
    }

    private static async Task RunScript(string connectionString, string script, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(script, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<string> RunHttpScript(string scriptLocation, CancellationToken cancellationToken)
    {
        TaskCompletionSource<string> tcs = new();
        System.Diagnostics.Process process = new System.Diagnostics.Process();
        System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
        startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
        startInfo.FileName = "httprunner";
        startInfo.Arguments = scriptLocation;
        process.StartInfo = startInfo;
        process.StartInfo.RedirectStandardOutput = true;
        process.OutputDataReceived += (sender, e) => tcs.TrySetResult(e.Data);
        process.ErrorDataReceived += (sender, e) => tcs.TrySetException(new Exception(e.Data));
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            await process.WaitForExitAsync(cancellationToken);
            process.Close();
        }
        catch (System.ComponentModel.Win32Exception winEx)
        {
            tcs.TrySetException(winEx);
        }

        return await tcs.Task;
    }
}