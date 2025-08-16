using MediatR;

namespace PixelBadger.ContextualRetrieval.Application.Commands.Ingest;

public class IngestRequest : IRequest<IngestResponse>
{
    public string Content { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}