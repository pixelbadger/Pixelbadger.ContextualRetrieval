using Microsoft.Extensions.Logging;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Domain.Models;
using PixelBadger.ContextualRetrieval.Domain.Services;

namespace PixelBadger.ContextualRetrieval.Application.Components;

public class DocumentIngest : IDocumentIngest
{
    private readonly IDocumentChunker _documentChunker;
    private readonly IContextGenerator _contextGenerator;
    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly ILogger<DocumentIngest> _logger;

    public DocumentIngest(
        IDocumentChunker documentChunker,
        IContextGenerator contextGenerator,
        IEmbeddingGenerator embeddingGenerator,
        IDocumentChunkRepository documentChunkRepository,
        ILogger<DocumentIngest> logger)
    {
        _documentChunker = documentChunker;
        _contextGenerator = contextGenerator;
        _embeddingGenerator = embeddingGenerator;
        _documentChunkRepository = documentChunkRepository;
        _logger = logger;
    }

    public async Task IngestAsync(Guid id, string content, string fileName)
    {
        _logger.LogInformation("Ingesting document: {FileName}", fileName);

        List<string> chunks = _documentChunker.Chunk(content);

        _logger.LogInformation("Processing {ChunkCount} chunks from {FileName}", chunks.Count, fileName);

        for (int i = 0; i < chunks.Count; i++)
        {
            string chunk = chunks[i];
            _logger.LogInformation("Processing chunk {ChunkIndex}/{TotalChunks}...", i + 1, chunks.Count);

            string context = await _contextGenerator.GenerateAsync(content, chunk);
            string contextualChunk = $"{chunk}\n\nContext: {context}";
            float[] embedding = await _embeddingGenerator.GenerateAsync(contextualChunk);

            DocumentChunk documentChunk = new DocumentChunk
            {
                Id = Guid.NewGuid().ToString(),
                DocumentId = id.ToString(),
                ChunkText = chunk,
                Context = context,
                Embedding = new ReadOnlyMemory<float>(embedding),
                SourceFile = fileName,
            };

            await _documentChunkRepository.UpsertAsync(documentChunk);
        }

        _logger.LogInformation("Successfully ingested {ChunkCount} chunks from {FileName}", chunks.Count, fileName);
    }
}