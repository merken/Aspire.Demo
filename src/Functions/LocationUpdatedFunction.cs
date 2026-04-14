// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Azure.Messaging.ServiceBus;
using Domain;
using Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Functions;

public class LocationUpdatedFunction(ILogger<LocationUpdatedFunction> logger, ILocationRepository locationRepository)
{
    [Function(nameof(LocationUpdatedFunction))]
    public async Task Run(
        // Requires the ServiceBusConnection__fullyQualifiedNamespace, ServiceBusConnection__credential and ServiceBusConnection__clientId environment variable to be set directly on the app (not via KeyVault)
        [ServiceBusTrigger("location-update", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        using var scope = logger.BeginScope("Location Update for {messageId}", message.MessageId);
        LocationUpdate? locationUpdate = message.Body.ToObjectFromJson<LocationUpdate>();
        if (locationUpdate == null)
        {
            logger.LogInformation(
                $"Could not deserialize message body to {nameof(LocationUpdate)} object. Message ID: {{id}}",
                message.MessageId);
            return;
        }

        Location? locationToUpdate = await locationRepository.GetLocationById(locationUpdate.Id);
        if (locationToUpdate == null)
        {
            logger.LogInformation(
                $"Could not find location with ID {locationUpdate.Id} in the database. Message ID: {{id}}",
                message.MessageId);
            return;
        }

        locationToUpdate.IsActive = locationUpdate.IsActive;

        if (!await locationRepository.UpdateLocation(locationToUpdate))
        {
            logger.LogWarning("Could not update location in the database. Message ID: {id}", message.MessageId);
        }

        logger.LogInformation("Location updated successfully. Message ID: {id}", message.MessageId);

        // Complete the message
        await messageActions.CompleteMessageAsync(message);
    }
}