using PixelBadger.ContextualRetrieval.Domain.Model;

namespace PixelBadger.ContextualRetrieval.Domain.Data;

public interface IIngestRequestRepository
{
    Task AddAsync(IngestRequest ingestRequest, CancellationToken cancellationToken);
    Task<ICollection<IngestRequest>> GetBatchAsync(int count, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
