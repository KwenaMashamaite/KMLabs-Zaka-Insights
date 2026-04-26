using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for Discovery Bank.
    /// </summary>
    [ApiController]
    [Route("api/discovery-bank")]
    [Authorize]
    [StatementImportExceptionFilter]
    public class DiscoveryBankController : ControllerBase
    {
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ILogger<DiscoveryBankController> _logger;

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
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(IFormFile file, CancellationToken ct)
        {
            _logger.LogInformation("Discovery statement import requested.");

            using var stream = file.OpenReadStream();
            await _discoveryBankService.ImportStatementAsync(stream, ct);

            _logger.LogInformation("Discovery statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }

        /// <summary>
        /// Gets imported Discovery Bank accounts.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Discovery Bank accounts.</returns>
        [HttpGet("accounts")]
        public async Task<IActionResult> GetAccounts(CancellationToken ct)
        {
            var accounts = await _discoveryBankService.GetAccountsAsync(ct);
            var result = ApiResponse<IReadOnlyList<BankAccountInfo>>.SuccessResponse(
                "Accounts retrieved successfully.",
                accounts);

            return Ok(result);
        }

        /// <summary>
        /// Gets imported Discovery Bank transactions.
        /// </summary>
        /// <param name="filter">The transaction filter and sort options.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching imported transactions.</returns>
        [HttpPost("transactions")]
        public async Task<IActionResult> GetTransactions([FromBody] DiscoveryBankTransactionFilter filter, CancellationToken ct)
        {
            var transactions = await _discoveryBankService.GetTransactionsAsync(filter, ct);
            var result = ApiResponse<IReadOnlyList<DiscoveryBankTransaction>>.SuccessResponse(
                "Transactions retrieved successfully.",
                transactions);

            return Ok(result);
        }

        /// <summary>
        /// Gets calculated Discovery Bank transaction summaries.
        /// </summary>
        /// <param name="filter">The transaction filter used to calculate the summaries.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The calculated transaction summaries.</returns>
        [HttpPost("transactions/summaries")]
        public async Task<IActionResult> GetTransactionSummaries([FromBody] DiscoveryBankTransactionFilter filter, CancellationToken ct)
        {
            var summaries = await _discoveryBankService.GetTransactionSummariesAsync(filter, ct);
            var result = ApiResponse<IReadOnlyList<TransactionSummary>>.SuccessResponse(
                "Transaction summaries retrieved successfully.",
                summaries);

            return Ok(result);
        }
    }
}
