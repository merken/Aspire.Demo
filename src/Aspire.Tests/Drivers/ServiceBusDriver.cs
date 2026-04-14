// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Azure.Messaging.ServiceBus;

namespace Aspire.Tests.Drivers;

public sealed record ServiceBusTestMessage(
    string QueueName,
    string MessageBody,
    Guid MessageId,
    Guid CorrelationId,
    string? SessionId = null);

public class ServiceBusDriver(ResourceCommandService commandService, ServiceBusClient serviceBusClient)
{
    public async Task Send(ServiceBusTestMessage message)
    {
        var sender = serviceBusClient.CreateSender(message.QueueName);
        var serviceBusMessage = new ServiceBusMessage(message.MessageBody)
        {
            CorrelationId = message.CorrelationId.ToString("N"),
            MessageId = message.MessageId.ToString("N"),
            ContentType = "application/json"
        };
        if (!string.IsNullOrEmpty(message.SessionId))
            serviceBusMessage.SessionId = message.SessionId;

        await sender.SendMessageAsync(serviceBusMessage);
    }
}