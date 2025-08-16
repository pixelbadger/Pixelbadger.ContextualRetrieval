namespace PixelBadger.ContextualRetrieval.Application.Components;

/// <summary>
/// Orchestrates ingestion of a document
/// </summary>
public interface IDocumentIngest
{
    /// <summary>
    /// Ingests the supplied content.
    /// </summary>
    /// <param name="id">The ID of the document</param>
    /// <param name="content">The content to be ingested.</param>
    /// <param name="fileName">The name of the file the content originated in.</param>
    Task IngestAsync(Guid id, string content, string fileName);
}