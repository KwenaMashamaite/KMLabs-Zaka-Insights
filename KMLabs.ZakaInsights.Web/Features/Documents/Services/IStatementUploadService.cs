using Microsoft.AspNetCore.Components.Forms;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Services
{
    public interface IStatementUploadService
    {
        IReadOnlyList<StatementProviderOption> Providers { get; }

        Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            bool isSavingsAccount,
            string? savingsName,
            CancellationToken ct = default);
    }
}
