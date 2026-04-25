namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides Capitec Bank business operations.
    /// </summary>
    public interface ICapitecBankService
    {
        /// <summary>
        /// Imports an official Capitec PDF statement from the supplied stream.
        /// </summary>
        /// <param name="stream">A readable stream containing the Capitec PDF statement.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>A task that completes when the statement has been imported.</returns>
        Task ImportStatementAsync(Stream stream, CancellationToken ct = default);
    }
}
