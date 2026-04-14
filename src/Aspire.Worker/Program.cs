using Aspire.Worker;
using Infrastructure.SqlServer;

var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();

builder.Services.AddHostedService<Worker>();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(Worker.ActivitySourceName));

builder.Services.ConfigureSqlServer(builder.Configuration);

var host = builder.Build();
host.Run();