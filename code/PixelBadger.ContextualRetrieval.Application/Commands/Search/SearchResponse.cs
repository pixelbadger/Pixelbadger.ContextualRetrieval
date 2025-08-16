using PixelBadger.ContextualRetrieval.Application.Dtos;
using PixelBadger.ContextualRetrieval.Domain.Models;

namespace PixelBadger.ContextualRetrieval.Application.Commands.Search;

public class SearchResponse : IResponse
{
    public List<SearchResultDto> Results { get; set; } = new();
    public string Query { get; set; } = string.Empty;
    public int TotalResults { get; set; }
    public Status Status { get; set; }
}