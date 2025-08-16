using MediatR;
using PixelBadger.ContextualRetrieval.Application.Components;
using PixelBadger.ContextualRetrieval.Application.Dtos;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Domain.Models;

namespace PixelBadger.ContextualRetrieval.Application.Commands.Search;

internal class SearchRequestHandler : IRequestHandler<SearchRequest, SearchResponse>
{
    private readonly IEmbeddingGenerator _embeddingService;
    private readonly IDocumentChunkRepository _vectorStoreService;

    public SearchRequestHandler(IEmbeddingGenerator embeddingService, IDocumentChunkRepository vectorStoreService)
    {
        _embeddingService = embeddingService;
        _vectorStoreService = vectorStoreService;
    }
    public async Task<SearchResponse> Handle(SearchRequest request, CancellationToken cancellationToken)
    {
        float[] queryEmbedding = await _embeddingService.GenerateAsync(request.Query);
        List<DocumentChunk> chunks = await _vectorStoreService.QueryAsync(queryEmbedding, request.TopK);

        List<SearchResultDto> results = chunks.Select(chunk => new SearchResultDto
        {
            ChunkText = chunk.ChunkText,
            Context = chunk.Context,
            SourceFile = chunk.SourceFile,
            Similarity = chunk.Similarity
        }).ToList();

        return new SearchResponse
        {
            Results = results,
            TotalResults = results.Count(),
            Query = request.Query,
            Status = Status.Success
        };
    }
}
