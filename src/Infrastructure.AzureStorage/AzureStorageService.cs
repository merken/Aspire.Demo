using System.Text;
using Azure.Storage.Blobs;

namespace Infrastructure.AzureStorage;

public class AzureStorageService(AzureStorageOptions options) : IStorageService
{
    private BlobServiceClient? _client = null;
    private string _containerName = "weather-cache";

    private BlobServiceClient EnsureClient()
    {
        if (_client is not null)
            return _client;
        _client = new BlobServiceClient(options.ConnectionString);
        return _client;
    }

    public async Task<bool> IsHealthy()
    {
        var containerClient = EnsureClient().GetBlobContainerClient(_containerName);
        return await containerClient.ExistsAsync();
    }

    public async Task<bool> AddBlob(byte[] data, string containerName, string fileName)
    {
        var containerClient = EnsureClient().GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(fileName);

        await blobClient.UploadAsync(new BinaryData(data));

        return true;
    }

    public async Task<string?> GetBlob(string containerName, string fileName)
    {
        var containerClient = EnsureClient().GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(fileName);

        if (!await blobClient.ExistsAsync())
        {
            return null;
        }

        Stream downloadStream = await blobClient.OpenReadAsync().ConfigureAwait(false);
        return await GetStringAsync(downloadStream).ConfigureAwait(false);
    }

    private static async Task<string> GetStringAsync(Stream stream)
    {
        using MemoryStream ms = new();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();
        return Encoding.UTF8.GetString(bytes);
    }
}