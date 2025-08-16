using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.SqliteVec;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Domain.Models;

#pragma warning disable SKEXP0001

namespace PixelBadger.ContextualRetrieval.Infrastructure.Data;

public class SqliteDocumentChunkRepository : IDocumentChunkRepository
{
    private readonly SqliteCollection<int, DocumentChunk> _collection;

    public SqliteDocumentChunkRepository(string connectionString)
    {
        SqliteVectorStore vectorStore = new SqliteVectorStore(connectionString);
        _collection = vectorStore.GetCollection<int, DocumentChunk>("document_chunks");
    }

    public async Task InitializeAsync()
    {
        await _collection.EnsureCollectionExistsAsync();
    }

    public async Task UpsertAsync(DocumentChunk chunk)
    {
        try
        {
            await _collection.UpsertAsync(chunk);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    public async Task<List<DocumentChunk>> QueryAsync(float[] queryEmbedding, int topK = 5)
    {
        List<DocumentChunk> results = new List<DocumentChunk>();

        await foreach (VectorSearchResult<DocumentChunk> result in _collection.SearchAsync(queryEmbedding, topK))
        {
            if (result.Record != null)
            {
                result.Record.Similarity = result.Score ?? 0.0;
                results.Add(result.Record);
            }
        }

        return results;
    }
}