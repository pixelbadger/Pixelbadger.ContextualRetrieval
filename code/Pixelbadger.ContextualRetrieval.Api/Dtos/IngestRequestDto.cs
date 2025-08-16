namespace PixelBadger.ContextualRetrieval.Api.Dtos;

public class IngestRequestDto
{
    public string Content { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}