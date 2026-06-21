using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides a unified view of financial accounts and transactions.
    /// </summary>
    [ApiController]
    [Route("api/financial-data")]
    [Authorize]
    public sealed class FinancialDataController : ControllerBase
    {
        private readonly IFinancialDataService _financialDataService;

        public FinancialDataController(IFinancialDataService financialDataService)
        {
            _financialDataService = financialDataService;
        }

        /// <summary>
        /// Gets financial accounts for the selected provider.
        /// </summary>
        [HttpGet("providers/{provider}/accounts")]
        public async Task<IActionResult> GetAccounts(string provider, CancellationToken ct)
        {
            var accounts = await _financialDataService.GetAccountsAsync(provider, ct);
            var result = ApiResponse<IReadOnlyList<ZInAccount>>.SuccessResponse(
                "Accounts retrieved successfully.",
                accounts);

            return Ok(result);
        }

        /// <summary>
        /// Gets matching transactions and their calculated summaries.
        /// </summary>
        [HttpPost("providers/{provider}/transactions/query")]
        public async Task<IActionResult> QueryTransactions(
            string provider,
            [FromBody] ZInTransactionFilter filter,
            CancellationToken ct)
        {
            var queryResult = await _financialDataService.QueryTransactionsAsync(provider, filter, ct);
            var result = ApiResponse<ZInTransactionQueryResult>.SuccessResponse(
                "Transactions retrieved successfully.",
                queryResult);

            return Ok(result);
        }
    }
}
