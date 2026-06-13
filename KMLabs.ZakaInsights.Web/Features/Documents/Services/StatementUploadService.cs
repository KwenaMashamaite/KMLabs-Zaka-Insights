using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Services
{
    public sealed class StatementUploadService : IStatementUploadService
    {
        private readonly IZakaInsightsClient _zakaInsightsClient;

        public StatementUploadService(IZakaInsightsClient zakaInsightsClient)
        {
            _zakaInsightsClient = zakaInsightsClient;
        }

        public IReadOnlyList<StatementProviderOption> Providers { get; } =
        [
            new(
                "capitec",
                "Capitec Bank",
                "Capitec statements.",
                "api/capitec-bank/statements/import/pdf/bulk",
                "api/capitec-bank/statements/import/pdf"),
            new(
                "discovery",
                "Discovery Bank",
                "Discovery Bank statements.",
                "api/discovery-bank/statements/import/pdf/bulk",
                "api/discovery-bank/statements/import/pdf")
        ];

        public async Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            bool isSavingsAccount,
            string? savingsName,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadFileAsync(provider, file, isSavingsAccount, savingsName, ct);
                    results.Add(new StatementUploadFileResult(file.Name, result.Success, result.Message));
                }
                catch (Exception ex)
                {
                    results.Add(new StatementUploadFileResult(file.Name, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;
            var message = FormatUploadMessage(importedCount, failedCount, results.Count);

            return new StatementUploadResult(importedCount > 0, message, results);
        }

        private async Task<StatementUploadResult> UploadFileAsync(
            StatementProviderOption provider,
            IBrowserFile file,
            bool isSavingsAccount,
            string? savingsName,
            CancellationToken ct)
        {
            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream(long.MaxValue, ct);
            using var fileContent = new StreamContent(stream);

            content.Add(new StringContent(isSavingsAccount.ToString()), "isSavingsAccount");
            content.Add(new StringContent(isSavingsAccount ? savingsName?.Trim() ?? string.Empty : string.Empty), "savingsName");
            content.Add(fileContent, "file", file.Name);

            using var response = await _zakaInsightsClient.PostMultipartAsync(provider.SingleFileEndpoint, content, ct);
            var result = await ReadApiResultAsync(response, ct);

            return result with { Success = response.IsSuccessStatusCode };
        }

        private static string FormatUploadMessage(int importedCount, int failedCount, int totalCount)
        {
            if (failedCount == 0)
            {
                return importedCount == 1
                    ? "Statement imported successfully."
                    : $"{importedCount} statements imported successfully.";
            }

            if (importedCount == 0)
            {
                return failedCount == 1
                    ? "The statement could not be imported."
                    : "No statements could be imported.";
            }

            return $"{importedCount} of {totalCount} statements imported. {failedCount} failed.";
        }

        private static async Task<StatementUploadResult> ReadApiResultAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await response.Content.ReadAsStringAsync(ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                var message = response.IsSuccessStatusCode
                    ? "Statement uploaded successfully."
                    : "The statement could not be uploaded.";

                return new StatementUploadResult(response.IsSuccessStatusCode, message, []);
            }

            try
            {
                using var document = JsonDocument.Parse(body);
                var message = body;

                if (document.RootElement.TryGetProperty("message", out var messageElement))
                {
                    message = messageElement.GetString() ?? body;
                }

                return new StatementUploadResult(
                    response.IsSuccessStatusCode,
                    message,
                    ReadFileResults(document.RootElement));
            }
            catch (JsonException)
            {
            }

            return new StatementUploadResult(response.IsSuccessStatusCode, body, []);
        }

        private static IReadOnlyList<StatementUploadFileResult> ReadFileResults(JsonElement root)
        {
            if (!root.TryGetProperty("data", out var data) ||
                data.ValueKind != JsonValueKind.Object ||
                !data.TryGetProperty("files", out var files) ||
                files.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var results = new List<StatementUploadFileResult>();

            foreach (var file in files.EnumerateArray())
            {
                var fileName = file.TryGetProperty("fileName", out var fileNameElement)
                    ? fileNameElement.GetString() ?? "Statement"
                    : "Statement";
                var success = file.TryGetProperty("success", out var successElement) && successElement.GetBoolean();
                var message = file.TryGetProperty("message", out var messageElement)
                    ? messageElement.GetString() ?? string.Empty
                    : string.Empty;

                results.Add(new StatementUploadFileResult(fileName, success, message));
            }

            return results;
        }
    }
}
