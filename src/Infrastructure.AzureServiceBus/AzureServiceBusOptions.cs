// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

namespace Infrastructure.AzureServiceBus;

public class AzureServiceBusOptions
{
    public string ConnectionString { get; set; } = null!;

    public const string SectionName = "AzureServiceBus";

    public void Validate()
    {
        if (string.IsNullOrEmpty(ConnectionString))
        {
            throw new ArgumentException("Azure Service Bus connection string cannot be null or empty",
                nameof(ConnectionString));
        }
    }
}
