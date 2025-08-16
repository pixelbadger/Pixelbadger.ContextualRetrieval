using MediatR;
using ModelContextProtocol.Server;
using PixelBadger.ContextualRetrieval.Application.Commands.Search;
using System.ComponentModel;

namespace PixelBadger.ContextualRetrieval.Api.Tools;

[McpServerToolType]
public class SearchTools
{
    private readonly IMediator _mediator;
    private readonly ILogger<SearchTools> _logger;

    public SearchTools(IMediator mediator, ILogger<SearchTools> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [McpServerTool]
    [Description("Search for contextually relevant document chunks based on a query. Returns the most similar content with relevance scores.")]
    public async Task<string> SearchDocuments(
        [Description("The search query to find relevant documents")] string query,
        [Description("Number of top results to return (default: 5, max: 20)")] int topK = 5)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return "Error: Query cannot be empty.";
            }

            if (topK <= 0 || topK > 20)
            {
                topK = 5;
            }

            _logger.LogInformation("MCP Search request for: {Query}", query);

            var searchResponse = await _mediator.Send(new SearchRequest
            {
                Query = query,
                TopK = topK
            });

            if (searchResponse.Results == null || !searchResponse.Results.Any())
            {
                return $"No results found for query: '{query}'";
            }

            var results = searchResponse.Results.Select((result, index) => 
                $"Result {index + 1}:\n" +
                $"Content: {result.ChunkText}\n" +
                $"Context: {result.Context}\n" +
                $"Source: {result.SourceFile}\n" +
                $"Similarity: {result.Similarity:F3}\n");

            return $"Search Results for '{query}' ({searchResponse.TotalResults} total results):\n\n" +
                   string.Join("\n---\n\n", results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MCP search tool");
            return $"Error searching documents: {ex.Message}";
        }
    }
}