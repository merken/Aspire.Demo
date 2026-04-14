// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

namespace Infrastructure.AzureStorage;

public class AzureStorageOptions
{
    public string ConnectionString { get; set; } = null!;

    public const string SectionName = "AzureStorage";

    public void Validate()
    {
        if (string.IsNullOrEmpty(ConnectionString))
        {
            throw new ArgumentException("Azure Storage connection string cannot be null or empty",
                nameof(ConnectionString));
        }
    }
}