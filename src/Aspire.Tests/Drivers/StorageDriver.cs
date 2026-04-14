// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Azure.Storage.Blobs;

namespace Aspire.Tests.Drivers;

public class StorageDriver(BlobServiceClient client)
{
    public async Task<string> AddBlob(byte[] data, string containerName, string fileName)
    {
        var containerClient = client.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(fileName);
        using var stream = new MemoryStream(data);
        var response = await blobClient.UploadAsync(stream);
        // return the url
        return $"{containerClient.Uri}/{fileName}";
    }
}
