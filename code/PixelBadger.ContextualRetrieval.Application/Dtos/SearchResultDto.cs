namespace PixelBadger.ContextualRetrieval.Application.Dtos;

public class SearchResultDto
{
    public string ChunkText { get; set; } = string.Empty;
    public string Context { get; set; } = string.Empty;
    public string SourceFile { get; set; } = string.Empty;
    public double Similarity { get; set; }
}
