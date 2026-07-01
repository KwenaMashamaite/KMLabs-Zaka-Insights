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
        /// Gets financial accounts across supported providers.
        /// </summary>
        [HttpGet("accounts")]
        public async Task<IActionResult> GetAccounts(CancellationToken ct)
        {
            var accounts = await _financialDataService.GetAccountsAsync(ct);
            var result = ApiResponse<IReadOnlyList<ZInAccount>>.SuccessResponse(
                "Accounts retrieved successfully.",
                accounts);

            return Ok(result);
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
        /// Updates the selected financial account.
        /// </summary>
        [HttpPut("providers/{provider}/accounts/{accountNumber}")]
        public async Task<IActionResult> UpdateAccount(
            string provider,
            string accountNumber,
            [FromBody] UpdateZInAccountRequest request,
            CancellationToken ct)
        {
            var account = await _financialDataService.UpdateAccountAsync(provider, accountNumber, request, ct);
            var result = ApiResponse<ZInAccount>.SuccessResponse("Account updated successfully.", account);
            return Ok(result);
        }

        /// <summary>
        /// Permanently deletes the selected financial account and its associated information.
        /// </summary>
        [HttpDelete("providers/{provider}/accounts/{accountNumber}")]
        public async Task<IActionResult> DeleteAccount(
            string provider,
            string accountNumber,
            CancellationToken ct)
        {
            await _financialDataService.DeleteAccountAsync(provider, accountNumber, ct);
            var result = ApiResponse<object>.SuccessResponse("Account deleted successfully.", new { });
            return Ok(result);
        }

        /// <summary>
        /// Gets the current-month credit utilization for the selected account.
        /// </summary>
        [HttpGet("providers/{provider}/accounts/{accountNumber}/credit-utilization")]
        public async Task<IActionResult> GetCreditUtilization(
            string provider,
            string accountNumber,
            CancellationToken ct)
        {
            var utilization = await _financialDataService.GetCreditUtilizationAsync(provider, accountNumber, ct);
            var result = ApiResponse<ZInCreditUtilization>.SuccessResponse("Credit utilization retrieved successfully.", utilization);
            return Ok(result);
        }

        /// <summary>
        /// Gets combined credit utilization across selected accounts.
        /// </summary>
        [HttpPost("credit-utilization/combined")]
        public async Task<IActionResult> GetCombinedCreditUtilization(
            [FromBody] ZInCombinedCreditUtilizationRequest request,
            CancellationToken ct)
        {
            var utilization = await _financialDataService.GetCombinedCreditUtilizationAsync(request, ct);
            var result = ApiResponse<ZInCreditUtilization>.SuccessResponse(
                "Combined credit utilization retrieved successfully.",
                utilization);
            return Ok(result);
        }

        /// <summary>
        /// Sets the utilization target for the selected credit account.
        /// </summary>
        [HttpPut("providers/{provider}/accounts/{accountNumber}/credit-utilization-target")]
        public async Task<IActionResult> SetCreditUtilizationTarget(
            string provider,
            string accountNumber,
            [FromBody] UpdateZInUtilizationTargetRequest request,
            CancellationToken ct)
        {
            var utilization = await _financialDataService.SetCreditUtilizationTargetAsync(provider, accountNumber, request, ct);
            var result = ApiResponse<ZInCreditUtilization>.SuccessResponse("Utilization target updated successfully.", utilization);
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

        /// <summary>
        /// Gets matching transactions across selected providers and their calculated summaries.
        /// </summary>
        [HttpPost("transactions/query")]
        public async Task<IActionResult> QueryTransactions(
            [FromBody] ZInMultiProviderTransactionQueryRequest request,
            CancellationToken ct)
        {
            var queryResult = await _financialDataService.QueryTransactionsAsync(request, ct);
            var result = ApiResponse<ZInTransactionQueryResult>.SuccessResponse(
                "Transactions retrieved successfully.",
                queryResult);

            return Ok(result);
        }

        /// <summary>
        /// Sets a user-defined transaction description override.
        /// </summary>
        [HttpPut("providers/{provider}/transactions/{transactionId:int}/description-override")]
        public async Task<IActionResult> UpdateTransactionDescriptionOverride(
            string provider,
            int transactionId,
            [FromBody] UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.UpdateTransactionDescriptionOverrideAsync(
                provider,
                transactionId,
                request,
                ct);

            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction description updated successfully.",
                transaction);

            return Ok(result);
        }

        /// <summary>
        /// Clears a user-defined transaction description override.
        /// </summary>
        [HttpDelete("providers/{provider}/transactions/{transactionId:int}/description-override")]
        public async Task<IActionResult> ClearTransactionDescriptionOverride(
            string provider,
            int transactionId,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.ClearTransactionDescriptionOverrideAsync(
                provider,
                transactionId,
                ct);

            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction description override cleared successfully.",
                transaction);

            return Ok(result);
        }
    }
}
