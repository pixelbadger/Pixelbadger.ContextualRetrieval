using Microsoft.Extensions.Hosting;
using PixelBadger.ContextualRetrieval.Application.Components;
using PixelBadger.ContextualRetrieval.Domain.Data;

namespace PixelBadger.ContextualRetrieval.Application.Services;

internal class IngestBackgroundService : BackgroundService
{
    private readonly IIngestRequestRepository _ingestRequestRepository;
    private readonly IDocumentIngest _documentIngestService;

    public IngestBackgroundService(IIngestRequestRepository ingestRequestRepository, IDocumentIngest documentIngestService)
    {
        _ingestRequestRepository = ingestRequestRepository;
        _documentIngestService = documentIngestService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        PeriodicTimer time = new(TimeSpan.FromSeconds(5));

        while (await time.WaitForNextTickAsync(stoppingToken))
        {
            await DoProcessing(stoppingToken);
        }
    }

    private async Task DoProcessing(CancellationToken stoppingToken)
    {
        const int BatchSize = 20;

        var requests = await _ingestRequestRepository.GetBatchAsync(BatchSize, stoppingToken);
        while (requests.Count > 0)
        {
            foreach (var request in requests)
            {
                // don't cancel while processing a request
                await _documentIngestService.IngestAsync(request.Id, request.Content, request.FileName);
                await _ingestRequestRepository.DeleteAsync(request.Id, CancellationToken.None);

                // throw to exit foreach loop if cancelling
                stoppingToken.ThrowIfCancellationRequested();
            }
            requests = await _ingestRequestRepository.GetBatchAsync(BatchSize, stoppingToken);
        }
    }

}
