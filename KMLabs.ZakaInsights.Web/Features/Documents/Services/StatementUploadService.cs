using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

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
                FinancialProviders.CapitecKey,
                FinancialProviders.CapitecDisplayName,
                $"{FinancialProviders.CapitecName} statements.",
                $"api/{FinancialProviders.CapitecKey}-bank/statements/import/pdf/bulk",
                $"api/{FinancialProviders.CapitecKey}-bank/statements/import/pdf"),
            new(
                FinancialProviders.DiscoveryKey,
                FinancialProviders.DiscoveryDisplayName,
                $"{FinancialProviders.DiscoveryDisplayName} statements.",
                $"api/{FinancialProviders.DiscoveryKey}-bank/statements/import/pdf/bulk",
                $"api/{FinancialProviders.DiscoveryKey}-bank/statements/import/pdf")
        ];

        public IReadOnlyList<StatementProviderOption> TransactionProviders { get; } =
        [
            new(
                FinancialProviders.DiscoveryKey,
                FinancialProviders.DiscoveryDisplayName,
                $"{FinancialProviders.DiscoveryDisplayName} transactions.",
                $"api/{FinancialProviders.DiscoveryKey}-bank/transactions/import/csv",
                $"api/{FinancialProviders.DiscoveryKey}-bank/transactions/import/csv")
        ];

        public IReadOnlyList<StatementProviderOption> PaySlipProviders { get; } =
        [
            new(
                "Sage",
                "Sage",
                "Sage payslips.",
                "api/salary/payslips/import/Sage",
                "api/salary/payslips/import/Sage")
        ];

        /// <inheritdoc />
        public IReadOnlyList<StatementProviderOption> CarFinanceProviders { get; } =
        [new("volkswagen-financial-services", "Volkswagen Financial Services", "Car finance statements.",
            "api/loans/car-finance/import/volkswagen-financial-services", "api/loans/car-finance/import/volkswagen-financial-services")];

        public IReadOnlyList<BenefitUploadOption> Benefits { get; } =
        [
            new(
                "PetrolCard",
                "Petrol card",
                [
                    new(
                        "StandardBank",
                        "Standard Bank",
                        "Standard Bank petrol-card statements.",
                        "api/benefits/PetrolCard/import/StandardBank",
                        "api/benefits/PetrolCard/import/StandardBank")
                ])
        ];

        public async Task<StatementUploadResult> UploadAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadFileAsync(provider, file, ct);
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

        public async Task<StatementUploadResult> UploadPaySlipsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadPaySlipFileAsync(provider, file, ct);
                    results.Add(new StatementUploadFileResult(file.Name, result.Success, result.Message));
                }
                catch (Exception ex)
                {
                    results.Add(new StatementUploadFileResult(file.Name, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;
            var message = FormatUploadMessage(importedCount, failedCount, results.Count, "payslip", "payslips");

            return new StatementUploadResult(importedCount > 0, message, results);
        }

        public async Task<StatementUploadResult> UploadTransactionsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadTransactionFileAsync(provider, file, ct);
                    results.Add(new StatementUploadFileResult(file.Name, result.Success, result.Message));
                }
                catch (Exception ex)
                {
                    results.Add(new StatementUploadFileResult(file.Name, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;
            var message = FormatUploadMessage(importedCount, failedCount, results.Count, "transaction file", "transaction files");

            return new StatementUploadResult(importedCount > 0, message, results);
        }

        /// <inheritdoc />
        public async Task<StatementUploadResult> UploadBenefitsAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadFileAsync(provider, file, ct);
                    results.Add(new StatementUploadFileResult(file.Name, result.Success, result.Message));
                }
                catch (Exception ex)
                {
                    results.Add(new StatementUploadFileResult(file.Name, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;
            var message = FormatUploadMessage(
                importedCount,
                failedCount,
                results.Count,
                "benefit statement",
                "benefit statements");

            return new StatementUploadResult(importedCount > 0, message, results);
        }

        /// <inheritdoc />
        public async Task<StatementUploadResult> UploadCarFinanceAsync(
            StatementProviderOption provider,
            IReadOnlyCollection<IBrowserFile> files,
            CancellationToken ct = default)
        {
            var results = new List<StatementUploadFileResult>();

            foreach (var file in files)
            {
                try
                {
                    var result = await UploadFileAsync(provider, file, ct);
                    results.Add(new StatementUploadFileResult(file.Name, result.Success, result.Message));
                }
                catch (Exception ex)
                {
                    results.Add(new StatementUploadFileResult(file.Name, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;
            var message = FormatUploadMessage(
                importedCount,
                failedCount,
                results.Count,
                "car finance statement",
                "car finance statements");

            return new StatementUploadResult(importedCount > 0, message, results);
        }

        private async Task<StatementUploadResult> UploadFileAsync(
            StatementProviderOption provider,
            IBrowserFile file,
            CancellationToken ct)
        {
            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream(long.MaxValue, ct);
            using var fileContent = new StreamContent(stream);

            content.Add(fileContent, "file", file.Name);

            using var response = await _zakaInsightsClient.PostMultipartAsync(provider.SingleFileEndpoint, content, ct);
            var result = await ReadApiResultAsync(response, ct);

            return result with { Success = response.IsSuccessStatusCode };
        }

        private async Task<StatementUploadResult> UploadTransactionFileAsync(
            StatementProviderOption provider,
            IBrowserFile file,
            CancellationToken ct)
        {
            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream(long.MaxValue, ct);
            using var fileContent = new StreamContent(stream);

            content.Add(fileContent, "file", file.Name);

            using var response = await _zakaInsightsClient.PostMultipartAsync(provider.SingleFileEndpoint, content, ct);
            var result = await ReadApiResultAsync(response, ct);

            return result with { Success = response.IsSuccessStatusCode };
        }

        private async Task<StatementUploadResult> UploadPaySlipFileAsync(
            StatementProviderOption provider,
            IBrowserFile file,
            CancellationToken ct)
        {
            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream(long.MaxValue, ct);
            using var fileContent = new StreamContent(stream);

            content.Add(fileContent, "file", file.Name);

            using var response = await _zakaInsightsClient.PostMultipartAsync(provider.SingleFileEndpoint, content, ct);
            var result = await ReadApiResultAsync(response, ct);

            return result with { Success = response.IsSuccessStatusCode };
        }

        private static string FormatUploadMessage(
            int importedCount,
            int failedCount,
            int totalCount,
            string singular = "statement",
            string plural = "statements")
        {
            if (failedCount == 0)
            {
                return importedCount == 1
                    ? $"{Capitalize(singular)} imported successfully."
                    : $"{importedCount} {plural} imported successfully.";
            }

            if (importedCount == 0)
            {
                return failedCount == 1
                    ? $"The {singular} could not be imported."
                    : $"No {plural} could be imported.";
            }

            return $"{importedCount} of {totalCount} {plural} imported. {failedCount} failed.";
        }

        private static string Capitalize(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? value
                : $"{char.ToUpperInvariant(value[0])}{value[1..]}";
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
