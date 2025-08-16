namespace PixelBadger.ContextualRetrieval.Application.Components;

/// <summary>
/// Generates embeddings for the supplied text
/// </summary>
public interface IEmbeddingGenerator
{
    /// <summary>
    /// Generates embeddings from the supplied text
    /// </summary>
    /// <param name="text">The text to be embedded</param>
    /// <returns>An array of float representing the vectorized embeddings</returns>
    Task<float[]> GenerateAsync(string text);
}