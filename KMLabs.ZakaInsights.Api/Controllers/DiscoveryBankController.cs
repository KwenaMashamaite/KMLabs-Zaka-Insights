using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Statements;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for Discovery Bank.
    /// </summary>
    [ApiController]
    [Route($"api/{FinancialProviders.DiscoveryKey}-bank")]
    [Authorize]
    [StatementImportExceptionFilter]
    public class DiscoveryBankController : ControllerBase
    {
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ILogger<DiscoveryBankController> _logger;

        /// <summary>
        /// Creates a new Discovery Bank controller.
        /// </summary>
        /// <param name="discoveryBankService">The service that manages Discovery Bank imports.</param>
        /// <param name="logger">The logger used for import request diagnostics.</param>
        public DiscoveryBankController(
            IDiscoveryBankService discoveryBankService,
            ILogger<DiscoveryBankController> logger)
        {
            _discoveryBankService = discoveryBankService;
            _logger = logger;
        }

        /// <summary>
        /// Imports an official Discovery Bank PDF statement.
        /// </summary>
        /// <param name="file">The official Discovery Bank PDF statement to import.</param>
        /// <param name="savingsName">The user's savings label for the imported savings account.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(
            IFormFile file,
            [FromForm] string? savingsName,
            CancellationToken ct)
        {
            _logger.LogInformation("Discovery statement import requested.");

            using var stream = file.OpenReadStream();
            var options = BuildImportOptions(savingsName);
            await _discoveryBankService.ImportStatementAsync(stream, options, ct);

            _logger.LogInformation("Discovery statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }

        /// <summary>
        /// Imports official Discovery Bank PDF statements.
        /// </summary>
        /// <param name="files">The official Discovery Bank PDF statements to import.</param>
        /// <param name="savingsName">The user's savings label for imported savings accounts.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>The import result for each submitted statement.</returns>
        [HttpPost("statements/import/pdf/bulk")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf", ParameterName = "files")]
        public async Task<IActionResult> ImportStatementPdfs(
            [FromForm] List<IFormFile> files,
            [FromForm] string? savingsName,
            CancellationToken ct)
        {
            _logger.LogInformation("Bulk Discovery Bank statement import requested for {Count} files.", files.Count);

            var options = BuildImportOptions(savingsName);
            var importFiles = files
                .Select(file => new StatementImportFile(file.FileName, file.OpenReadStream, options))
                .ToList();

            var importResult = await _discoveryBankService.ImportStatementsAsync(importFiles, ct);
            var message = FormatBulkImportMessage(importResult);
            var result = importResult.ImportedCount > 0
                ? ApiResponse<StatementImportBatchResult>.SuccessResponse(message, importResult)
                : ApiResponse<StatementImportBatchResult>.ErrorResponse(message, importResult);

            _logger.LogInformation(
                "Bulk Discovery Bank statement import completed. Imported: {ImportedCount}. Failed: {FailedCount}.",
                importResult.ImportedCount,
                importResult.FailedCount);

            return importResult.ImportedCount > 0 ? Ok(result) : BadRequest(result);
        }

        /// <summary>
        /// Imports a Discovery Bank CSV transaction extract.
        /// </summary>
        /// <param name="file">The Discovery Bank CSV transaction extract to import.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the transactions are accepted for import.</returns>
        [HttpPost("transactions/import/csv")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".csv")]
        public async Task<IActionResult> ImportTransactionsCsv(IFormFile file, CancellationToken ct)
        {
            _logger.LogInformation("Discovery transactions CSV import requested.");

            using var stream = file.OpenReadStream();
            await _discoveryBankService.ImportTransactionsCsvAsync(stream, file.FileName, ct);

            _logger.LogInformation("Discovery transactions CSV import completed.");

            var result = ApiResponse<object>.SuccessResponse("Transactions imported successfully.");
            return Ok(result);
        }

        private static string FormatBulkImportMessage(StatementImportBatchResult result)
        {
            if (result.FailedCount == 0)
            {
                return result.ImportedCount == 1
                    ? "Statement imported successfully."
                    : $"{result.ImportedCount} statements imported successfully.";
            }

            if (result.ImportedCount == 0)
            {
                return result.FailedCount == 1
                    ? "The statement could not be imported."
                    : "No statements could be imported.";
            }

            return $"{result.ImportedCount} of {result.TotalCount} statements imported. {result.FailedCount} failed.";
        }

        private static StatementImportOptions BuildImportOptions(string? savingsName)
        {
            return new StatementImportOptions(
                false,
                savingsName);
        }
    }
}
