using Microsoft.AspNetCore.Components.Forms;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Services
{
    public interface IStatementUploadService
    {
        IReadOnlyList<StatementProviderOption> Providers { get; }

        IReadOnlyList<StatementProviderOption> TransactionProviders { get; }

        IReadOnlyList<StatementProviderOption> PaySlipProviders { get; }

        /// <summary>Gets the finance providers supported by the car finance statement upload workflow.</summary>
        IReadOnlyList<StatementProviderOption> CarFinanceProviders { get; }

        /// <summary>Uploads vehicle finance statements to the selected provider endpoint.</summary>
        /// <param name="provider">The selected finance provider.</param>
        /// <param name="files">The PDF statement files to upload.</param>
        /// <param name="ct">A token used to cancel the uploads.</param>
        /// <returns>The combined upload result and the outcome of each file.</returns>
        Task<StatementUploadResult> UploadCarFinanceAsync(StatementProviderOption provider, IReadOnlyCollection<IBrowserFile> files, CancellationToken ct = default);

        /// <summary>
        /// Gets the benefit categories and providers supported by the upload workflow.
        /// </summary>
        IReadOnlyList<BenefitUploadOption> Benefits { get; }

        Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);

        Task<StatementUploadResult> UploadTransactionsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);

        Task<StatementUploadResult> UploadPaySlipsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);

        /// <summary>
        /// Uploads benefit statements to the selected provider endpoint.
        /// </summary>
        /// <param name="provider">The selected benefit provider.</param>
        /// <param name="files">The statement files to upload.</param>
        /// <param name="ct">A token used to cancel the uploads.</param>
        /// <returns>The result for the complete upload selection and each file.</returns>
        Task<StatementUploadResult> UploadBenefitsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);
    }
}
