namespace PixelBadger.ContextualRetrieval.Application.Commands.Ingest;

public class IngestResponse : IResponse
{
    public string Message { get; set; } = string.Empty;
    public Status Status { get; set; }
}