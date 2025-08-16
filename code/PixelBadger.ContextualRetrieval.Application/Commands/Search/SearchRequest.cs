using MediatR;

namespace PixelBadger.ContextualRetrieval.Application.Commands.Search;

public class SearchRequest : IRequest<SearchResponse>
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; }
}