using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;

namespace Infrastructure.AzureServiceBus;

public class AzureServiceBusClient(AzureServiceBusOptions options) : IBusClient
{
    private readonly ServiceBusClient _serviceBusClient = new(options.ConnectionString);
    private readonly ConcurrentDictionary<string, ServiceBusSender> _queueSenders = new();

    public async Task<bool> IsHealthy()
    {
        ServiceBusSender sender = GetOrCreateSender("health");
        await sender.SendMessageAsync(new ServiceBusMessage("Health check message"));
        return true;
    }

    public async Task<bool> SendMessage(BusMessage message)
    {
        ServiceBusSender sender = GetOrCreateSender(message.QueueName);
        string content = message.MessageBody;

        var serviceBusMessage = new ServiceBusMessage(content)
        {
            CorrelationId = message.CorrelationId.ToString("N"),
            MessageId = message.MessageId.ToString("N"),
            ContentType = "text/plain"
        };
        await sender.SendMessageAsync(serviceBusMessage);

        return true;
    }

    private ServiceBusSender GetOrCreateSender(string queueName)
    {
        if (_queueSenders.TryGetValue(queueName, out ServiceBusSender? sender))
            return sender;
        sender = _serviceBusClient.CreateSender(queueName);
        _queueSenders.TryAdd(queueName, sender);
        return sender;
    }
}