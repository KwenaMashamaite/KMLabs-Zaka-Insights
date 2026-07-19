namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Protects the password associated with an individual retained document.
    /// </summary>
    public interface IStoredDocumentPasswordProtector
    {
        /// <summary>
        /// Protects a document password for metadata storage.
        /// </summary>
        /// <param name="password">The document password.</param>
        /// <returns>The protected password value.</returns>
        string Protect(string password);

        /// <summary>
        /// Recovers a document password from its protected metadata value.
        /// </summary>
        /// <param name="protectedPassword">The protected password value.</param>
        /// <returns>The recovered document password.</returns>
        string Unprotect(string protectedPassword);
    }
}
