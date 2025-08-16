using Microsoft.Extensions.VectorData;

namespace PixelBadger.ContextualRetrieval.Domain.Models;

public class DocumentChunk
{
    [VectorStoreKey]
    public string Id { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "document_id")]
    public string DocumentId { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "chunk_text")]
    public string ChunkText { get; set; } = string.Empty;

    [VectorStoreData(StorageName = "context")]
    public string Context { get; set; } = string.Empty;

    [VectorStoreVector(Dimensions: 3072, DistanceFunction = DistanceFunction.CosineDistance)]
    public ReadOnlyMemory<float> Embedding { get; set; }

    [VectorStoreData(StorageName = "source_file")]
    public string SourceFile { get; set; } = string.Empty;

    public double Similarity { get; set; }
}