using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Statements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for Capitec Bank.
    /// </summary>
    [ApiController]
    [Route("api/capitec-bank")]
    [Authorize]
    [StatementImportExceptionFilter]
    public class CapitecBankController : ControllerBase
    {
        private readonly ICapitecBankService _capitecBankService;
        private readonly ILogger<CapitecBankController> _logger;

        public CapitecBankController(
            ICapitecBankService capitecBankService,
            ILogger<CapitecBankController> logger)
        {
            _capitecBankService = capitecBankService;
            _logger = logger;
        }

        /// <summary>
        /// Imports an official Capitec PDF statement.
        /// </summary>
        /// <param name="file">The official Capitec PDF statement to import.</param>
        /// <param name="isSavingsAccount">Indicates whether the imported bank account is used as a savings account.</param>
        /// <param name="savingsName">The user's savings label for the imported bank account.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(
            IFormFile file,
            [FromForm] bool isSavingsAccount,
            [FromForm] string? savingsName,
            CancellationToken ct)
        {
            _logger.LogInformation("Capitec statement import requested.");

            using var stream = file.OpenReadStream();
            var options = BuildImportOptions(isSavingsAccount, savingsName);
            await _capitecBankService.ImportStatementAsync(stream, options, ct);

            _logger.LogInformation("Capitec statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }

        /// <summary>
        /// Imports official Capitec PDF statements.
        /// </summary>
        /// <param name="files">The official Capitec PDF statements to import.</param>
        /// <param name="isSavingsAccount">Indicates whether the imported bank account is used as a savings account.</param>
        /// <param name="savingsName">The user's savings label for the imported bank account.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>The import result for each submitted statement.</returns>
        [HttpPost("statements/import/pdf/bulk")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf", ParameterName = "files")]
        public async Task<IActionResult> ImportStatementPdfs(
            [FromForm] List<IFormFile> files,
            [FromForm] bool isSavingsAccount,
            [FromForm] string? savingsName,
            CancellationToken ct)
        {
            _logger.LogInformation("Bulk Capitec statement import requested for {Count} files.", files.Count);

            var options = BuildImportOptions(isSavingsAccount, savingsName);
            var importFiles = files
                .Select(file => new StatementImportFile(file.FileName, file.OpenReadStream, options))
                .ToList();

            var importResult = await _capitecBankService.ImportStatementsAsync(importFiles, ct);
            var message = FormatBulkImportMessage(importResult);
            var result = importResult.ImportedCount > 0
                ? ApiResponse<StatementImportBatchResult>.SuccessResponse(message, importResult)
                : ApiResponse<StatementImportBatchResult>.ErrorResponse(message, importResult);

            _logger.LogInformation(
                "Bulk Capitec statement import completed. Imported: {ImportedCount}. Failed: {FailedCount}.",
                importResult.ImportedCount,
                importResult.FailedCount);

            return importResult.ImportedCount > 0 ? Ok(result) : BadRequest(result);
        }

        /// <summary>
        /// Gets imported Capitec accounts.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Capitec accounts.</returns>
        [HttpGet("accounts")]
        public async Task<IActionResult> GetAccounts(CancellationToken ct)
        {
            var accounts = await _capitecBankService.GetAccountsAsync(ct);
            var result = ApiResponse<IReadOnlyList<BankAccountInfo>>.SuccessResponse(
                "Accounts retrieved successfully.",
                accounts);

            return Ok(result);
        }

        /// <summary>
        /// Gets imported Capitec transactions.
        /// </summary>
        /// <param name="filter">The transaction filter and sort options.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching imported transactions.</returns>
        [HttpPost("transactions")]
        public async Task<IActionResult> GetTransactions([FromBody] CapitecBankTransactionFilter filter, CancellationToken ct)
        {
            var transactions = await _capitecBankService.GetTransactionsAsync(filter, ct);
            var result = ApiResponse<IReadOnlyList<CapitecBankTransaction>>.SuccessResponse(
                "Transactions retrieved successfully.",
                transactions);

            return Ok(result);
        }

        /// <summary>
        /// Gets calculated Capitec transaction summaries.
        /// </summary>
        /// <param name="filter">The transaction filter used to calculate the summaries.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The calculated transaction summaries.</returns>
        [HttpPost("transactions/summaries")]
        public async Task<IActionResult> GetTransactionSummaries([FromBody] CapitecBankTransactionFilter filter, CancellationToken ct)
        {
            var summaries = await _capitecBankService.GetTransactionSummariesAsync(filter, ct);
            var result = ApiResponse<IReadOnlyList<TransactionSummary>>.SuccessResponse(
                "Transaction summaries retrieved successfully.",
                summaries);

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

        private static StatementImportOptions BuildImportOptions(bool isSavingsAccount, string? savingsName)
        {
            return new StatementImportOptions(
                isSavingsAccount,
                isSavingsAccount ? savingsName : null);
        }
    }
}
