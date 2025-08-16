using MediatR;
using Microsoft.Extensions.Logging;
using PixelBadger.ContextualRetrieval.Domain.Data;

namespace PixelBadger.ContextualRetrieval.Application.Commands.Ingest;

internal class IngestRequestHandler : IRequestHandler<IngestRequest, IngestResponse>
{
    private readonly IIngestRequestRepository _ingestRequestRepository;
    private readonly ILogger<IngestRequestHandler> _logger;

    public IngestRequestHandler(IIngestRequestRepository ingestRequestRepository, ILogger<IngestRequestHandler> logger)
    {
        _ingestRequestRepository = ingestRequestRepository;
        _logger = logger;
    }

    public async Task<IngestResponse> Handle(IngestRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Content))
            {
                return new IngestResponse
                {
                    Message = "Content cannot be empty",
                    Status = Status.ValidationError
                };
            }

            await _ingestRequestRepository.AddAsync(new Domain.Model.IngestRequest
            {
                Id = Guid.NewGuid(),
                Content = request.Content,
                FileName = request.FileName,
            }, cancellationToken);

            return new IngestResponse
            {
                Message = $"Prepared document for ingest: {request.FileName}",
                Status = Status.Success
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting document");
            return new IngestResponse
            {
                Message = $"Error ingesting document: {ex.Message}",
                Status = Status.SystemError
            };
        }
    }
}
