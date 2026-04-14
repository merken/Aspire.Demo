using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Aspire.Hosting.Azure;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;

namespace Aspire.AppHost;

internal class LocationUpdate
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
}

internal sealed record ServiceBusTestCommand(
    string QueueName,
    string MessageBody,
    Guid MessageId,
    Guid CorrelationId,
    string? SessionId = null);

[SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly")]
internal static class ServiceBusResourceExtensions
{
    /// <summary>
    /// Add a test command button to the Aspire UI.
    /// </summary>
    /// <param name="builder">The Azure service bus resource.</param>
    /// <param name="command">The <see cref="ServiceBusTestCommand"/> to add to the UI.</param>
    /// <returns></returns>
    [Experimental("ASPIREINTERACTION001")]
    internal static IResourceBuilder<AzureServiceBusResource> WithUpdateLocationCommand(
        this IResourceBuilder<AzureServiceBusResource> builder)
    {
        builder.ApplicationBuilder.Services.AddSingleton<ServiceBusClient>(provider =>
        {
            var connectionString = builder.Resource.ConnectionStringExpression
                .GetValueAsync(CancellationToken.None).GetAwaiter().GetResult();
            return new ServiceBusClient(connectionString);
        });

        builder.WithCommand("UpdateLocation", $"Update Location", async (c) =>
        {
            var inputs = new List<InteractionInput>
            {
                new()
                {
                    Name = "Location ID",
                    InputType = InputType.Number,
                    Required = true,
                    Placeholder = "1, 2, 3, ..."
                },
                new()
                {
                    Name = "Is Active",
                    InputType = InputType.Boolean,
                    Required = false
                }
            };

            var interactionService = c.ServiceProvider.GetRequiredService<IInteractionService>();
            var inputResult = await interactionService.PromptInputsAsync(
                title: "Update Location",
                message: "Provide Location Parameters:",
                inputs: inputs);

            var serviceBusClient = c.ServiceProvider.GetRequiredService<ServiceBusClient>();
            LocationUpdate update = new LocationUpdate()
            {
                Id = Convert.ToInt32(inputResult.Data[0].Value),
                IsActive = Convert.ToBoolean(inputResult.Data[1].Value)
            };
            var serviceBusMessage =
                new ServiceBusMessage(JsonSerializer.Serialize(update, JsonSerializerOptions.Default))
                {
                    CorrelationId = Guid.CreateVersion7().ToString("N"),
                    MessageId = Guid.CreateVersion7().ToString("N"),
                    ContentType = "application/json"
                };

            await serviceBusClient.CreateSender("location-update")
                .SendMessageAsync(serviceBusMessage);

            return new ExecuteCommandResult { Success = true };
        }, new CommandOptions()
        {
            IconName = "Edit",
            IconVariant = IconVariant.Filled,
        });

        return builder;
    }
}