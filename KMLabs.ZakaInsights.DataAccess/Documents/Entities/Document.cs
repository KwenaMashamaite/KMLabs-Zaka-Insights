using KMLabs.ZakaInsights.DataAccess.Documents.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Documents.Entities
{
    /// <summary>
    /// Stores metadata for a document retained by the application.
    /// </summary>
    public sealed class Document
    {
        /// <summary>
        /// Gets or sets the document identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the user that owns the document.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the document type.
        /// </summary>
        public DocumentType DocumentType { get; set; }

        /// <summary>
        /// Gets or sets the original file name.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored file name.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored file content type.
        /// </summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored file size in bytes.
        /// </summary>
        public long SizeBytes { get; set; }

        /// <summary>
        /// Gets or sets the path of the stored file relative to the configured document root.
        /// </summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stable application key used to locate a generated document.
        /// </summary>
        public string? StorageKey { get; set; }

        /// <summary>
        /// Gets or sets the protected value of the password that secures this retained document.
        /// </summary>
        public string? ProtectedPassword { get; set; }

        /// <summary>
        /// Gets or sets the date and time the document metadata was created.
        /// </summary>
        public DateTime CreatedAtUtc { get; set; }
    }
}
