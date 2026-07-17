using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Statements;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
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
        private readonly IDocumentRetentionService _documentRetentionService;
        private readonly ILogger<DiscoveryBankController> _logger;

        /// <summary>
        /// Creates a new Discovery Bank controller.
        /// </summary>
        /// <param name="documentRetentionService">The service that imports and retains source documents.</param>
        /// <param name="logger">The logger used for import request diagnostics.</param>
        public DiscoveryBankController(
            IDocumentRetentionService documentRetentionService,
            ILogger<DiscoveryBankController> logger)
        {
            _documentRetentionService = documentRetentionService;
            _logger = logger;
        }

        /// <summary>
        /// Imports an official Discovery Bank PDF statement.
        /// </summary>
        /// <param name="file">The official Discovery Bank PDF statement to import.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(
            IFormFile file,
            CancellationToken ct)
        {
            _logger.LogInformation("Discovery statement import requested.");

            using var stream = file.OpenReadStream();
            await _documentRetentionService.ImportDiscoveryStatementAsync(stream, file.FileName, file.ContentType, ct);

            _logger.LogInformation("Discovery statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }

        /// <summary>
        /// Imports official Discovery Bank PDF statements.
        /// </summary>
        /// <param name="files">The official Discovery Bank PDF statements to import.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>The import result for each submitted statement.</returns>
        [HttpPost("statements/import/pdf/bulk")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf", ParameterName = "files")]
        public async Task<IActionResult> ImportStatementPdfs(
            [FromForm] List<IFormFile> files,
            CancellationToken ct)
        {
            _logger.LogInformation("Bulk Discovery Bank statement import requested for {Count} files.", files.Count);

            var fileResults = new List<StatementImportFileResult>();
            foreach (var file in files)
            {
                try
                {
                    await using var stream = file.OpenReadStream();
                    await _documentRetentionService.ImportDiscoveryStatementAsync(stream, file.FileName, file.ContentType, ct);
                    fileResults.Add(new StatementImportFileResult(file.FileName, true, "Statement imported successfully."));
                }
                catch (StatementImportValidationException ex)
                {
                    fileResults.Add(new StatementImportFileResult(file.FileName, false, ex.Message));
                }
                catch (DuplicateStatementRangeException ex)
                {
                    fileResults.Add(new StatementImportFileResult(file.FileName, false, ex.Message));
                }
            }

            var importResult = new StatementImportBatchResult(
                fileResults.Count,
                fileResults.Count(result => result.Success),
                fileResults.Count(result => !result.Success),
                fileResults);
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
            await _documentRetentionService.ImportDiscoveryTransactionsAsync(stream, file.FileName, file.ContentType, ct);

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

    }
}
