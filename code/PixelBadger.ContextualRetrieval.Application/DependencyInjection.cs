using Microsoft.Extensions.DependencyInjection;
using PixelBadger.ContextualRetrieval.Api.Services;
using PixelBadger.ContextualRetrieval.Application.Components;
using PixelBadger.ContextualRetrieval.Application.Services;
using PixelBadger.ContextualRetrieval.Domain.Services;

namespace PixelBadger.ContextualRetrieval.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
        });

        services.AddHostedService<IngestBackgroundService>();

        services.AddSingleton<IDocumentChunker, ParagraphDocumentChunker>();
        services.AddSingleton<IDocumentIngest, DocumentIngest>();
        services.AddSingleton<IContextGenerator, ContextGenerator>();
        services.AddSingleton<IEmbeddingGenerator, EmbeddingGenerator>();

        return services;
    }
}
