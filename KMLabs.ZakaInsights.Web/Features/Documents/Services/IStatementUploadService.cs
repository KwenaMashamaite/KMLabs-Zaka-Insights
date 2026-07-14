using Microsoft.AspNetCore.Components.Forms;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Services
{
    public interface IStatementUploadService
    {
        IReadOnlyList<StatementProviderOption> Providers { get; }

        IReadOnlyList<StatementProviderOption> TransactionProviders { get; }

        IReadOnlyList<StatementProviderOption> PaySlipProviders { get; }

        Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            bool isSavingsAccount,
            string? savingsName,
            CancellationToken ct = default);

        Task<StatementUploadResult> UploadTransactionsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);

        Task<StatementUploadResult> UploadPaySlipsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default);
    }
}
