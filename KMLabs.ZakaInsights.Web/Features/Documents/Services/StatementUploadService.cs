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
                "api/capitec-bank/statements/import/pdf/bulk"),
            new(
                "discovery",
                "Discovery Bank",
                "Discovery Bank statements.",
                "api/discovery-bank/statements/import/pdf/bulk")
        ];

        public async Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            bool isSavingsAccount,
            string? savingsName,
            CancellationToken ct = default)
        {
            using var content = new MultipartFormDataContent();
            var disposables = new List<IDisposable>();

            try
            {
                content.Add(new StringContent(isSavingsAccount.ToString()), "isSavingsAccount");
                content.Add(new StringContent(isSavingsAccount ? savingsName?.Trim() ?? string.Empty : string.Empty), "savingsName");

                foreach (var file in files)
                {
                    var stream = file.OpenReadStream(long.MaxValue, ct);
                    var fileContent = new StreamContent(stream);

                    disposables.Add(fileContent);
                    disposables.Add(stream);

                    content.Add(fileContent, "files", file.Name);
                }

                var response = await _zakaInsightsClient.PostMultipartAsync(provider.Endpoint, content, ct);
                var result = await ReadApiResultAsync(response, ct);

                return result with { Success = response.IsSuccessStatusCode };
            }
            finally
            {
                foreach (var disposable in disposables)
                {
                    disposable.Dispose();
                }
            }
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
