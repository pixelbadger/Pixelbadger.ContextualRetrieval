using Azure.Storage.Blobs;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Domain.Model;
using System.Text.Json;

namespace PixelBadger.ContextualRetrieval.Infrastructure.Data;

internal class AzureStorageIngestRequestRepository : IIngestRequestRepository
{
    BlobContainerClient _blobContainerClient;

    public AzureStorageIngestRequestRepository(BlobContainerClient blobContainerClient)
    {
        _blobContainerClient = blobContainerClient;
    }

    public async Task AddAsync(IngestRequest ingestRequest, CancellationToken cancellationToken)
    {
        BlobClient blobClient = _blobContainerClient.GetBlobClient($"{ingestRequest.Id}");
        BinaryData payload = BinaryData.FromString(JsonSerializer.Serialize(ingestRequest));
        await blobClient.UploadAsync(payload, cancellationToken);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        BlobClient blobClient = _blobContainerClient.GetBlobClient($"{id}");
        return blobClient.DeleteAsync();
    }

    public async Task<ICollection<IngestRequest>> GetBatchAsync(int count, CancellationToken cancellationToken)
    {
        List<IngestRequest> ingestRequests = new();
        int counter = 0;

        await foreach (var item in _blobContainerClient.GetBlobsAsync())
        {
            if (++counter > count)
            {
                break;
            }
            BlobClient blobClient = _blobContainerClient.GetBlobClient(item.Name);
            var result = await blobClient.DownloadContentAsync();
            IngestRequest? ingestRequest = result.Value.Content.ToObjectFromJson<IngestRequest>();
            if (ingestRequest is not null)
            {
                ingestRequests.Add(ingestRequest);
            }
        }

        return ingestRequests;
    }
}

