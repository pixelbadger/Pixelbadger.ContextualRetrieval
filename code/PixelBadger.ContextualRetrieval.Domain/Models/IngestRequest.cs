namespace PixelBadger.ContextualRetrieval.Domain.Model;

public class IngestRequest
{
    public Guid Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}