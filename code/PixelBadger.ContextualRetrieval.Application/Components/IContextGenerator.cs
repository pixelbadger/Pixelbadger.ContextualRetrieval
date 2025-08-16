namespace PixelBadger.ContextualRetrieval.Domain.Services;

/// <summary>
/// Generates additional contextual information for a chunk, using the full document as context.
/// </summary>
public interface IContextGenerator
{
    /// <summary>
    /// Generate chunk context
    /// </summary>
    /// <param name="document">The document to be used as context</param>
    /// <param name="chunk">The chunk to be contextualised</param>
    /// <returns></returns>
    Task<string> GenerateAsync(string document, string chunk);
}