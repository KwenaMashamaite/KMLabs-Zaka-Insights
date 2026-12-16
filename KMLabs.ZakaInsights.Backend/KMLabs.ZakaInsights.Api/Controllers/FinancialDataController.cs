using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.DTOs.Categorization;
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
        private readonly IDocumentService _documentService;

        /// <summary>
        /// Creates a new financial data controller.
        /// </summary>
        /// <param name="financialDataService">The service that provides account and transaction data.</param>
        /// <param name="documentService">The service that deletes retained documents.</param>
        public FinancialDataController(
            IFinancialDataService financialDataService,
            IDocumentService documentService)
        {
            _financialDataService = financialDataService;
            _documentService = documentService;
        }

        /// <summary>
        /// Gets financial accounts across supported providers.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's financial accounts.</returns>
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
        /// <param name="provider">The provider key.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's financial accounts for the selected provider.</returns>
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
        /// <param name="provider">The provider key.</param>
        /// <param name="accountNumber">The account number.</param>
        /// <param name="request">The account details to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated financial account.</returns>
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
        /// <param name="provider">The provider key.</param>
        /// <param name="accountNumber">The account number.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the account was deleted.</returns>
        [HttpDelete("providers/{provider}/accounts/{accountNumber}")]
        public async Task<IActionResult> DeleteAccount(
            string provider,
            string accountNumber,
            CancellationToken ct)
        {
            var account = (await _financialDataService.GetAccountsAsync(provider, ct))
                .FirstOrDefault(item => item.AccountNumber == accountNumber);
            var documentIds = account?.StatementHistory
                .Where(item => item.DocumentId.HasValue)
                .Select(item => item.DocumentId!.Value)
                .Distinct()
                .ToList() ?? [];

            await _financialDataService.DeleteAccountAsync(provider, accountNumber, ct);
            await _documentService.DeleteAsync(documentIds, ct);

            var result = ApiResponse<object>.SuccessResponse("Account deleted successfully.", new { });
            return Ok(result);
        }

        /// <summary>
        /// Permanently deletes a statement and its imported transaction data.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="accountNumber">The account number.</param>
        /// <param name="year">The statement year.</param>
        /// <param name="month">The statement month.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the statement was deleted.</returns>
        [HttpDelete("providers/{provider}/accounts/{accountNumber}/statements/{year:int}/{month:int}")]
        public async Task<IActionResult> DeleteStatement(
            string provider,
            string accountNumber,
            int year,
            int month,
            CancellationToken ct)
        {
            if (month < 1 || month > 12)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("Statement month is invalid."));
            }

            var statementMonth = new DateTime(year, month, 1);
            var account = (await _financialDataService.GetAccountsAsync(provider, ct))
                .FirstOrDefault(item => item.AccountNumber == accountNumber);
            var documentIds = account?.StatementHistory
                .Where(item => item.Month.Year == year && item.Month.Month == month && item.DocumentId.HasValue)
                .Select(item => item.DocumentId!.Value)
                .Distinct()
                .ToList() ?? [];

            await _financialDataService.DeleteStatementAsync(provider, accountNumber, statementMonth, ct);
            await _documentService.DeleteAsync(documentIds, ct);

            var result = ApiResponse<object>.SuccessResponse("Statement deleted successfully.", new { });
            return Ok(result);
        }

        /// <summary>
        /// Gets the current-month credit utilization for the selected account.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="accountNumber">The account number.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The account's credit utilization.</returns>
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
        /// <param name="request">The accounts to include in the utilization calculation.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The combined credit utilization.</returns>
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
        /// <param name="provider">The provider key.</param>
        /// <param name="accountNumber">The account number.</param>
        /// <param name="request">The utilization target to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated credit utilization.</returns>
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
        /// <param name="provider">The provider key.</param>
        /// <param name="filter">The transaction filters to apply.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The matching transactions and summary values.</returns>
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
        /// <param name="request">The providers and transaction filters to apply.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The matching transactions and summary values.</returns>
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

        /// <summary>Gets the split family for an owned transaction without loading the account ledger.</summary>
        /// <param name="provider">The financial provider identifier.</param>
        /// <param name="transactionId">The imported transaction or one of its split children.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The owned parent transaction and its current split lines.</returns>
        [HttpGet("providers/{provider}/transactions/{transactionId:int}/split")]
        public async Task<IActionResult> GetTransactionSplit(string provider, int transactionId, CancellationToken ct)
        {
            var records = await _financialDataService.GetTransactionSplitAsync(provider, transactionId, ct);
            if (records.Count == 0)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("The selected transaction could not be found."));
            }

            return Ok(ApiResponse<IReadOnlyList<ZInTransaction>>.SuccessResponse(
                "Transaction split retrieved successfully.", records));
        }

        /// <summary>
        /// Creates or replaces the child transactions for an imported parent transaction.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The authoritative imported parent transaction identifier.</param>
        /// <param name="request">The complete set of child transactions whose amounts must equal the parent amount.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The saved child transactions.</returns>
        [HttpPut("providers/{provider}/transactions/{transactionId:int}/split")]
        public async Task<IActionResult> SaveTransactionSplit(
            string provider,
            int transactionId,
            [FromBody] SaveZInTransactionSplitRequest request,
            CancellationToken ct)
        {
            try
            {
                var children = await _financialDataService.SaveTransactionSplitAsync(
                    provider,
                    transactionId,
                    request,
                    ct);
                var result = ApiResponse<IReadOnlyList<ZInTransaction>>.SuccessResponse(
                    "Transaction split saved successfully.",
                    children);
                return Ok(result);
            }
            catch (TransactionSplitConflictException ex)
            {
                return Conflict(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Updates one split child without changing the parent's reconciled total.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The split child transaction identifier.</param>
        /// <param name="request">The child values to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated split child.</returns>
        [HttpPut("providers/{provider}/transactions/{transactionId:int}/split-child")]
        public async Task<IActionResult> UpdateSplitTransaction(
            string provider,
            int transactionId,
            [FromBody] UpdateZInSplitTransactionRequest request,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.UpdateSplitTransactionAsync(
                provider,
                transactionId,
                request,
                ct);
            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Split transaction updated successfully.",
                transaction);
            return Ok(result);
        }

        /// <summary>
        /// Removes split children and restores the imported parent to reporting and calculations.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The authoritative imported parent transaction identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The restored imported transaction.</returns>
        [HttpDelete("providers/{provider}/transactions/{transactionId:int}/split")]
        public async Task<IActionResult> RevertTransactionSplit(
            string provider,
            int transactionId,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.RevertTransactionSplitAsync(provider, transactionId, ct);
            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction split reverted successfully.",
                transaction);
            return Ok(result);
        }

        /// <summary>Gets the immutable description and category override history for a transaction.</summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The override changes in reverse chronological order.</returns>
        [HttpGet("providers/{provider}/transactions/{transactionId:int}/override-history")]
        public async Task<IActionResult> GetTransactionOverrideHistory(
            string provider,
            int transactionId,
            CancellationToken ct)
        {
            var history = await _financialDataService.GetTransactionOverrideHistoryAsync(provider, transactionId, ct);
            return Ok(ApiResponse<IReadOnlyList<ZInTransactionOverrideHistoryEntry>>.SuccessResponse(
                "Transaction override history retrieved successfully.",
                history));
        }

        /// <summary>Gets active category override rules that apply to future imported transactions.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The current user's active future override rules across all providers.</returns>
        [HttpGet("transaction-override-rules")]
        public async Task<IActionResult> GetTransactionOverrideRules(CancellationToken ct)
        {
            var rules = await _financialDataService.GetTransactionOverrideRulesAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<ZInTransactionOverrideRule>>.SuccessResponse(
                "Future transaction override rules retrieved successfully.",
                rules));
        }

        /// <summary>Stops a category override rule from applying to future imported transactions.</summary>
        /// <param name="provider">The provider key that owns the rule.</param>
        /// <param name="ruleId">The provider rule identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response after the rule is removed.</returns>
        [HttpDelete("providers/{provider}/transaction-override-rules/{ruleId:int}")]
        public async Task<IActionResult> DeleteTransactionOverrideRule(
            string provider,
            int ruleId,
            CancellationToken ct)
        {
            await _financialDataService.DeleteTransactionOverrideRuleAsync(provider, ruleId, ct);
            return Ok(ApiResponse<object>.SuccessResponse(
                "Future transaction override rule cancelled successfully.",
                new { }));
        }

        /// <summary>Gets saved names applied to transactions across all providers.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The current user's saved transaction names.</returns>
        [HttpGet("transaction-name-rules")]
        public async Task<IActionResult> GetTransactionNameRules(CancellationToken ct)
        {
            var rules = await _financialDataService.GetTransactionNameRulesAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<ZInTransactionNameRule>>.SuccessResponse(
                "Transaction names retrieved successfully.",
                rules));
        }

        /// <summary>Updates a saved transaction name and its future-transaction setting.</summary>
        /// <param name="provider">The provider key that owns the rule.</param>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="request">The revised transaction name.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response after the name is updated.</returns>
        [HttpPut("providers/{provider}/transaction-name-rules/{ruleId:int}")]
        public async Task<IActionResult> UpdateTransactionNameRule(
            string provider,
            int ruleId,
            [FromBody] UpdateZInTransactionNameRuleRequest request,
            CancellationToken ct)
        {
            await _financialDataService.UpdateTransactionNameRuleAsync(provider, ruleId, request, ct);
            return Ok(ApiResponse<object>.SuccessResponse(
                "Transaction name updated successfully.",
                new { }));
        }

        /// <summary>Deletes a saved transaction name assignment.</summary>
        /// <param name="provider">The provider key that owns the rule.</param>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response after the name is deleted.</returns>
        [HttpDelete("providers/{provider}/transaction-name-rules/{ruleId:int}")]
        public async Task<IActionResult> DeleteTransactionNameRule(
            string provider,
            int ruleId,
            CancellationToken ct)
        {
            await _financialDataService.DeleteTransactionNameRuleAsync(provider, ruleId, ct);
            return Ok(ApiResponse<object>.SuccessResponse(
                "Transaction name deleted successfully.",
                new { }));
        }

        /// <summary>
        /// Sets a user-defined transaction description override.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The description override to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transaction.</returns>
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

        /// <summary>Assigns a customer-defined name to a transaction.</summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The name and application scope.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transaction.</returns>
        [HttpPut("providers/{provider}/transactions/{transactionId:int}/name")]
        public async Task<IActionResult> UpdateTransactionName(
            string provider,
            int transactionId,
            [FromBody] UpdateZInTransactionNameRequest request,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.UpdateTransactionNameAsync(
                provider,
                transactionId,
                request,
                ct);

            return Ok(ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction name saved successfully.",
                transaction));
        }

        /// <summary>
        /// Clears a user-defined transaction description override.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their description overrides cleared.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transaction.</returns>
        [HttpDelete("providers/{provider}/transactions/{transactionId:int}/description-override")]
        public async Task<IActionResult> ClearTransactionDescriptionOverride(
            string provider,
            int transactionId,
            [FromQuery] bool applyToMatchingTransactions,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.ClearTransactionDescriptionOverrideAsync(
                provider,
                transactionId,
                applyToMatchingTransactions,
                ct);

            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction description override cleared successfully.",
                transaction);

            return Ok(result);
        }

        /// <summary>
        /// Creates a shared custom transaction category through the legacy provider route.
        /// </summary>
        /// <param name="provider">The provider key retained for route compatibility.</param>
        /// <param name="request">The custom transaction category to create.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created transaction category name.</returns>
        [HttpPost("providers/{provider}/transaction-categories")]
        public async Task<IActionResult> CreateProviderCategory(
            string provider,
            [FromBody] CreateZInProviderCategoryRequest request,
            CancellationToken ct)
        {
            _ = provider;
            var cleanName = request.Category?.Trim();
            if (string.IsNullOrWhiteSpace(cleanName))
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("Category name is required."));
            }

            var category = (await _financialDataService.GetCustomTransactionCategoriesAsync(ct))
                .FirstOrDefault(item => string.Equals(item.Name, cleanName, StringComparison.OrdinalIgnoreCase));
            category ??= await _financialDataService.CreateCustomTransactionCategoryAsync(
                new SaveCustomTransactionCategoryRequest(cleanName),
                ct);
            return Ok(ApiResponse<string>.SuccessResponse(
                "Transaction category saved successfully.",
                category.Name));
        }

        /// <summary>
        /// Sets a user-defined transaction category override.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The provider category override to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transaction.</returns>
        [HttpPut("providers/{provider}/transactions/{transactionId:int}/category-override")]
        public async Task<IActionResult> UpdateTransactionCategoryOverride(
            string provider,
            int transactionId,
            [FromBody] UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.UpdateTransactionCategoryOverrideAsync(
                provider,
                transactionId,
                request,
                ct);

            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction category updated successfully.",
                transaction);

            return Ok(result);
        }

        /// <summary>
        /// Clears a user-defined transaction category override.
        /// </summary>
        /// <param name="provider">The provider key.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their category overrides cleared.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transaction.</returns>
        [HttpDelete("providers/{provider}/transactions/{transactionId:int}/category-override")]
        public async Task<IActionResult> ClearTransactionCategoryOverride(
            string provider,
            int transactionId,
            [FromQuery] bool applyToMatchingTransactions,
            CancellationToken ct)
        {
            var transaction = await _financialDataService.ClearTransactionCategoryOverrideAsync(
                provider,
                transactionId,
                applyToMatchingTransactions,
                ct);

            var result = ApiResponse<ZInTransaction>.SuccessResponse(
                "Transaction category override cleared successfully.",
                transaction);

            return Ok(result);
        }

        /// <summary>Gets customer-defined rules that extend automatic transfer matching.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The signed-in user's transfer rules.</returns>
        [HttpGet("transfer-rules")]
        public async Task<IActionResult> GetTransferRules(CancellationToken ct)
        {
            var rules = await _financialDataService.GetTransferRulesAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<ZInTransferRule>>.SuccessResponse(
                "Transfer rules retrieved successfully.",
                rules));
        }

        /// <summary>Gets the built-in transfer matching rules and their enabled state.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The transfer rules implemented by the application.</returns>
        [HttpGet("system-transfer-rules")]
        public async Task<IActionResult> GetSystemTransferRules(CancellationToken ct)
        {
            var rules = await _financialDataService.GetSystemTransferRulesAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<ZInSystemTransferRule>>.SuccessResponse(
                "System transfer rules retrieved successfully.",
                rules));
        }

        /// <summary>Creates a transfer rule from selected source and destination transactions.</summary>
        /// <param name="request">The selected accounts, transactions, type, and application scope.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created transfer rule.</returns>
        [HttpPost("transfer-rules")]
        public async Task<IActionResult> CreateTransferRule(
            [FromBody] SaveZInTransferRuleRequest request,
            CancellationToken ct)
        {
            var rule = await _financialDataService.CreateTransferRuleAsync(request, ct);
            return Ok(ApiResponse<ZInTransferRule>.SuccessResponse(
                "Transfer rule created successfully.",
                rule));
        }

        /// <summary>Updates a customer-defined transfer matching rule.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="request">The replacement rule definition.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated transfer rule.</returns>
        [HttpPut("transfer-rules/{ruleId:int}")]
        public async Task<IActionResult> UpdateTransferRule(
            int ruleId,
            [FromBody] SaveZInTransferRuleRequest request,
            CancellationToken ct)
        {
            var rule = await _financialDataService.UpdateTransferRuleAsync(ruleId, request, ct);
            return Ok(ApiResponse<ZInTransferRule>.SuccessResponse(
                "Transfer rule updated successfully.",
                rule));
        }

        /// <summary>Deletes a customer-defined transfer matching rule.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation after the rule is deleted.</returns>
        [HttpDelete("transfer-rules/{ruleId:int}")]
        public async Task<IActionResult> DeleteTransferRule(int ruleId, CancellationToken ct)
        {
            await _financialDataService.DeleteTransferRuleAsync(ruleId, ct);
            return Ok(ApiResponse<object>.SuccessResponse(
                "Transfer rule deleted successfully.",
                new { }));
        }
    }
}
