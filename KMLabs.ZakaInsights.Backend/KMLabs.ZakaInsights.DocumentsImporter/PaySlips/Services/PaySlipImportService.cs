using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Services
{
    /// <inheritdoc />
    public sealed class PaySlipImportService : IPaySlipImportService
    {
        private readonly IReadOnlyList<IPaySlipImporter> _importers;

        /// <summary>
        /// Initializes a new instance of the <see cref="PaySlipImportService"/> class.
        /// </summary>
        /// <param name="importers">The registered payslip importers.</param>
        internal PaySlipImportService(IEnumerable<IPaySlipImporter> importers)
        {
            _importers = importers.ToList();
        }

        /// <inheritdoc />
        public Task<int> ImportAsync(
            PaySlipProvider provider,
            Stream stream,
            string userId,
            CancellationToken ct = default)
        {
            var importer = _importers.FirstOrDefault(item => item.Provider == provider)
                ?? throw new InvalidOperationException($"No payslip importer registered for provider '{provider}'.");

            return importer.ImportAsync(stream, userId, ct);
        }
    }
}
