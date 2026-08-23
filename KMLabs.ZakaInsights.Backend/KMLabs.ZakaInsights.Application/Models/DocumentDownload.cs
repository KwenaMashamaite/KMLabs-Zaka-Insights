namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>
    /// Represents a document prepared for viewing or download.
    /// </summary>
    /// <param name="Content">The document content.</param>
    /// <param name="ContentType">The document content type.</param>
    /// <param name="FileName">The file name to present to the client.</param>
    public sealed record DocumentDownload(
        byte[] Content,
        string ContentType,
        string FileName);
}
