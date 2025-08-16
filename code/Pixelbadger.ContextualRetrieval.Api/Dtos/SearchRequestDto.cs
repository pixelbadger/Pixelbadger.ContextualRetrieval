namespace PixelBadger.ContextualRetrieval.Api.Dtos;

public class SearchRequestDto
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; } = 5;
}