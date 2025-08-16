using Microsoft.Extensions.AI;

namespace PixelBadger.ContextualRetrieval.Application.Components;

public class EmbeddingGenerator : IEmbeddingGenerator
{
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;

    public EmbeddingGenerator(IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
    {
        _embeddingGenerator = embeddingGenerator;
    }

    public async Task<float[]> GenerateAsync(string text)
    {
        GeneratedEmbeddings<Embedding<float>> embedding = await _embeddingGenerator.GenerateAsync([text]);
        return embedding.Single().Vector.ToArray();
    }
}