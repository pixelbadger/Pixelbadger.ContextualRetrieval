using PixelBadger.ContextualRetrieval.Application.Dtos;
using PixelBadger.ContextualRetrieval.Domain.Models;

namespace PixelBadger.ContextualRetrieval.Api.Dtos;

public class SearchResponseDto
{
    public List<SearchResultDto> Results { get; set; } = new();
    public string Query { get; set; } = string.Empty;
    public int TotalResults { get; set; }
}