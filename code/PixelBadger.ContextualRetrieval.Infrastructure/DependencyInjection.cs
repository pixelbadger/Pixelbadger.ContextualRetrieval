using Azure.Storage.Blobs;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using OpenAI;
using PixelBadger.ContextualRetrieval.Domain.Data;
using PixelBadger.ContextualRetrieval.Infrastructure.Data;
using System.ClientModel;
using System.ClientModel.Primitives;

#pragma warning disable SKEXP0001
#pragma warning disable SKEXP0010

namespace PixelBadger.ContextualRetrieval.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure OpenAI API key
        string? apiKey = configuration["OpenAI:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new InvalidOperationException("OpenAI API key not configured. Please set it in appsettings.json or environment variables.");
        }

        OpenAIClient openAIClient = new(new ApiKeyCredential(apiKey), new()
        {
            RetryPolicy = new ClientRetryPolicy(5)
        });

        // Configure Semantic Kernel
        IKernelBuilder kernelBuilder = Kernel.CreateBuilder();
        kernelBuilder.AddOpenAIChatCompletion(
            configuration["OpenAI:ChatModel"] ?? throw new ArgumentException("OpenAI:ChatModel not set."),
            openAIClient);

        kernelBuilder.AddOpenAIEmbeddingGenerator(
            configuration["OpenAI:EmbeddingModel"] ?? throw new ArgumentException("OpenAI:EmbeddingModel not set."),
            openAIClient);

        Kernel kernel = kernelBuilder.Build();
        services.AddSingleton(kernel);
        services.AddSingleton(kernel.GetRequiredService<IChatCompletionService>());
        services.AddSingleton(kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>());

        // Register data services
        services.AddSingleton(s => new BlobContainerClient(configuration["Azure:Storage:ConnectionString"], "ingestrequests"));
        services.AddSingleton<IIngestRequestRepository, AzureStorageIngestRequestRepository>();
        string connectionString = configuration["Database:ConnectionString"] ?? throw new ArgumentNullException("Vector store connection string not set.");
        services.AddSingleton<IDocumentChunkRepository, SqliteDocumentChunkRepository>(c => new SqliteDocumentChunkRepository(connectionString));

        return services;
    }
}
