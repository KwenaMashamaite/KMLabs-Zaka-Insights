using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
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
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(IFormFile file, CancellationToken ct)
        {
            _logger.LogInformation("Capitec statement import requested.");

            using var stream = file.OpenReadStream();
            await _capitecBankService.ImportStatementAsync(stream, ct);

            _logger.LogInformation("Capitec statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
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
    }
}
