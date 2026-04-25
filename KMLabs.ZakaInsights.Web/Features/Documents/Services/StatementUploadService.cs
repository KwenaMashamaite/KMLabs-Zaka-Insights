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
                "api/capitec-bank/statements/import/pdf"),
            new(
                "discovery",
                "Discovery Bank",
                "Discovery Bank statements.",
                "api/discovery-bank/statements/import/pdf")
        ];

        public async Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IBrowserFile file,
            CancellationToken ct = default)
        {
            await using var stream = file.OpenReadStream(long.MaxValue, ct);
            using var content = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);

            content.Add(fileContent, "file", file.Name);

            var response = await _zakaInsightsClient.PostMultipartAsync(provider.Endpoint, content, ct);
            var message = await ReadApiMessageAsync(response, ct);

            return new StatementUploadResult(response.IsSuccessStatusCode, message);
        }

        private static async Task<string> ReadApiMessageAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await response.Content.ReadAsStringAsync(ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                return response.IsSuccessStatusCode
                    ? "Statement uploaded successfully."
                    : "The statement could not be uploaded.";
            }

            try
            {
                using var document = JsonDocument.Parse(body);

                if (document.RootElement.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? body;
                }
            }
            catch (JsonException)
            {
            }

            return body;
        }
    }
}
