namespace PixelBadger.ContextualRetrieval.Application.Components;

public interface IDocumentChunker
{
    /// <summary>
    /// Chunks the supplied string.
    /// </summary>
    /// <param name="document">The document to be chunked</param>
    /// <returns>A list of chunks</returns>
    List<string> Chunk(string document);
}