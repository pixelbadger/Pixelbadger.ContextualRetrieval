using PixelBadger.ContextualRetrieval.Domain.Models;

namespace PixelBadger.ContextualRetrieval.Domain.Data;

public interface IDocumentChunkRepository
{
    Task InitializeAsync();
    Task UpsertAsync(DocumentChunk chunk);
    Task<List<DocumentChunk>> QueryAsync(float[] queryEmbedding, int topK = 5);
}