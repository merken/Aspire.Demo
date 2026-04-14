// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Functions;

public class PingReceivedFunction(ILogger<PingReceivedFunction> logger)
{
    [Function(nameof(PingReceivedFunction))]
    public async Task Run(
        // Requires the ServiceBusConnection__fullyQualifiedNamespace, ServiceBusConnection__credential and ServiceBusConnection__clientId environment variable to be set directly on the app (not via KeyVault)
        [ServiceBusTrigger("ping", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        logger.LogInformation("Message ID: {id}", message.MessageId);
        logger.LogInformation("Message Body: {body}", message.Body);
        logger.LogInformation("Message Content-Type: {contentType}", message.ContentType);

        logger.LogInformation("PONG");

        // Complete the message
        await messageActions.CompleteMessageAsync(message);
    }
}