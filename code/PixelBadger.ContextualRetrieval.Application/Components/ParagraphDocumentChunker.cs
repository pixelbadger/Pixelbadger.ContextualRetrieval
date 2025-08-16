using PixelBadger.ContextualRetrieval.Application.Components;

namespace PixelBadger.ContextualRetrieval.Api.Services;

/// <summary>
/// Chunks a document by paragraph.
/// </summary>
public class ParagraphDocumentChunker : IDocumentChunker
{
    /// <inheritdoc />
    public List<string> Chunk(string document)
    {
        string[] paragraphs = document.Split(["\n\n", "\r\n\r\n"], StringSplitOptions.RemoveEmptyEntries);
        return paragraphs
            .Where(p => !string.IsNullOrWhiteSpace(p) && p.Length > 12)
            .Select(p => p.Trim())
            .ToList();
    }
}