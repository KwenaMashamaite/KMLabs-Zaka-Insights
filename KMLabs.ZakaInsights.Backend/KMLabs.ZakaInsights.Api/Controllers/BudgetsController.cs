using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using KMLabs.ZakaInsights.Api.Auth;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides budget planning and spend tracking capabilities.
    /// </summary>
    [ApiController]
    [Route("api/budgets")]
    public sealed class BudgetsController : ControllerBase
    {
        private readonly IBudgetService _budgetService;

        /// <summary>
        /// Creates a new budgets controller.
        /// </summary>
        /// <param name="budgetService">The service that manages budgets and their items.</param>
        public BudgetsController(IBudgetService budgetService)
        {
            _budgetService = budgetService;
        }

        /// <summary>
        /// Gets budget items with spend progress.
        /// </summary>
        /// <param name="budgetMonth">An optional month used to narrow the result.</param>
        /// <param name="name">An optional exact budget item name for the unscoped read.</param>
        /// <param name="budgetId">The owning budget identifier for an exact-period read.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's budget items.</returns>
        [HttpGet("items")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
        public async Task<IActionResult> GetBudgetItems(
            [FromQuery] DateTime? budgetMonth,
            [FromQuery] string? name,
            [FromQuery] int? budgetId,
            CancellationToken ct)
        {
            if (budgetId.HasValue && (budgetId.Value <= 0 || budgetMonth is null || budgetMonth == default(DateTime)))
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("A budget ID and month are required."));
            }

            var budgetItems = budgetId.HasValue
                ? await _budgetService.GetBudgetItemsForPeriodAsync(budgetId.Value, budgetMonth!.Value, ct)
                : await _budgetService.GetBudgetItemsAsync(budgetMonth, name, ct);
            var result = ApiResponse<IReadOnlyList<BudgetItem>>.SuccessResponse(
                "Budget items retrieved successfully.",
                budgetItems);

            return Ok(result);
        }

        /// <summary>
        /// Gets budgets available for planning.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's budgets.</returns>
        [HttpGet]
        [Authorize(Policy = AuthorizationPolicies.BudgetRead)]
        public async Task<IActionResult> GetBudgets(CancellationToken ct)
        {
            var budgets = await _budgetService.GetBudgetsAsync(ct);
            var result = ApiResponse<IReadOnlyList<Budget>>.SuccessResponse(
                "Budgets retrieved successfully.",
                budgets);

            return Ok(result);
        }

        /// <summary>Gets the dates and status required by the period picker.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's selectable budget months.</returns>
        [HttpGet("periods")]
        [Authorize(Policy = AuthorizationPolicies.BudgetRead)]
        public async Task<IActionResult> GetBudgetPeriodOptions(CancellationToken ct)
        {
            var periods = await _budgetService.GetBudgetPeriodOptionsAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<BudgetPeriodOption>>.SuccessResponse(
                "Budget periods retrieved successfully.", periods));
        }

        /// <summary>Gets planning totals for an exact period.</summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="budgetMonth">The month within the requested budget.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The selected period, or not found if it is unavailable.</returns>
        [HttpGet("periods/{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetRead)]
        public async Task<IActionResult> GetBudgetPeriod(int id, [FromQuery] DateTime budgetMonth, CancellationToken ct)
        {
            if (id <= 0 || budgetMonth == default)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("A budget ID and month are required."));
            }

            var budget = await _budgetService.GetBudgetPeriodAsync(id, budgetMonth, ct);
            if (budget == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("Budget period not found."));
            }

            return Ok(ApiResponse<Budget>.SuccessResponse("Budget period retrieved successfully.", budget));
        }

        /// <summary>Gets the budget status displayed by Insights.</summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The active budget and a flag indicating whether it needs attention.</returns>
        [HttpGet("current")]
        [Authorize(Policy = AuthorizationPolicies.BudgetRead)]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
        public async Task<IActionResult> GetCurrentBudgetStatus(CancellationToken ct)
        {
            var status = await _budgetService.GetCurrentBudgetStatusAsync(ct);
            return Ok(ApiResponse<CurrentBudgetStatus>.SuccessResponse("Budget status retrieved successfully.", status));
        }

        /// <summary>Gets one budget item from an exact period.</summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="budgetId">The owning budget identifier.</param>
        /// <param name="budgetMonth">The month within the requested budget.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The selected item, or not found if it is unavailable.</returns>
        [HttpGet("items/{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
        public async Task<IActionResult> GetBudgetItem(
            int id, [FromQuery] int budgetId, [FromQuery] DateTime budgetMonth, CancellationToken ct)
        {
            if (id <= 0 || budgetId <= 0 || budgetMonth == default)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("A budget item ID, budget ID and month are required."));
            }

            var item = await _budgetService.GetBudgetItemAsync(id, budgetId, budgetMonth, ct);
            if (item == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("Budget item not found."));
            }

            return Ok(ApiResponse<BudgetItem>.SuccessResponse("Budget item retrieved successfully.", item));
        }

        /// <summary>Gets spending history for a recurring budget item.</summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="budgetId">The owning budget identifier.</param>
        /// <param name="budgetMonth">The month within the requested budget.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The item's recurring series, or not found if the source item is unavailable.</returns>
        [HttpGet("items/{id:int}/history")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
        public async Task<IActionResult> GetRecurringBudgetItemHistory(
            int id, [FromQuery] int budgetId, [FromQuery] DateTime budgetMonth, CancellationToken ct)
        {
            if (id <= 0 || budgetId <= 0 || budgetMonth == default)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse("A budget item ID, budget ID and month are required."));
            }

            var history = await _budgetService.GetRecurringBudgetItemHistoryAsync(id, budgetId, budgetMonth, ct);
            if (history == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse("Budget item not found."));
            }

            return Ok(ApiResponse<IReadOnlyList<BudgetItem>>.SuccessResponse("Budget item history retrieved successfully.", history));
        }

        /// <summary>
        /// Prepares the payslip-backed values for a new budget period.
        /// </summary>
        /// <param name="budgetMonth">The month represented by the budget period.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The proposed budget-period values.</returns>
        [HttpGet("proposal")]
        [Authorize(Policy = AuthorizationPolicies.BudgetProposalRead)]
        public async Task<IActionResult> GetBudgetPeriodProposal(
            [FromQuery] DateTime budgetMonth,
            CancellationToken ct)
        {
            try
            {
                var proposal = await _budgetService.GetBudgetPeriodProposalAsync(budgetMonth, ct);
                return Ok(ApiResponse<BudgetPeriodProposal>.SuccessResponse(
                    "Budget proposal retrieved successfully.",
                    proposal));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Creates a budget for the requested period.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created budgets.</returns>
        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.BudgetWrite)]
        public async Task<IActionResult> CreateBudget(
            [FromBody] CreateBudgetRequest request,
            CancellationToken ct)
        {
            try
            {
                var budgets = await _budgetService.CreateBudgetAsync(request, ct);
                var result = ApiResponse<IReadOnlyList<Budget>>.SuccessResponse(
                    "Budget created successfully.",
                    budgets);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Updates a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The revised budgets.</returns>
        [HttpPut("{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetWrite)]
        public async Task<IActionResult> UpdateBudget(
            int id,
            [FromBody] UpdateBudgetRequest request,
            CancellationToken ct)
        {
            try
            {
                var budgets = await _budgetService.UpdateBudgetAsync(id, request, ct);
                var result = ApiResponse<IReadOnlyList<Budget>>.SuccessResponse(
                    "Budget updated successfully.",
                    budgets);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>Deletes an unfinalized budget period and its budget items.</summary>
        /// <param name="id">The budget period identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response when the owned budget is deleted or does not exist.</returns>
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetWrite)]
        public async Task<IActionResult> DeleteBudget(int id, CancellationToken ct)
        {
            try
            {
                await _budgetService.DeleteBudgetAsync(id, ct);
                return Ok(ApiResponse<object>.SuccessResponse("Budget deleted successfully."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Finalizes a closed budget period, makes its budget items read-only, and queues its documents and emails.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The finalized budget period after its background document work has been queued.</returns>
        [HttpPost("{id:int}/finalize")]
        [Authorize(Policy = AuthorizationPolicies.BudgetWrite)]
        public async Task<IActionResult> FinalizeBudget(int id, CancellationToken ct)
        {
            try
            {
                var budget = await _budgetService.FinalizeBudgetAsync(id, ct);
                return Ok(ApiResponse<Budget>.SuccessResponse(
                    "Budget finalized successfully.",
                    budget));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Gets provider-specific transaction values used for budget matching.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The transaction values available for budget matching.</returns>
        [HttpGet("rule-options")]
        [HttpPost("rule-options")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
        public async Task<IActionResult> GetRuleOptions(CancellationToken ct)
        {
            var options = await _budgetService.GetRuleOptionsAsync(ct);
            var result = ApiResponse<IReadOnlyList<BudgetRuleOptions>>.SuccessResponse(
                "Budget item rule options retrieved successfully.",
                options);

            return Ok(result);
        }

        /// <summary>
        /// Creates a budget item defined by spend-matching rules.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The budget item with its calculated spend progress.</returns>
        [HttpPost("items")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsWrite)]
        public async Task<IActionResult> CreateBudgetItem([FromBody] CreateBudgetItemRequest request, CancellationToken ct)
        {
            try
            {
                var budgetItem = await _budgetService.CreateBudgetItemAsync(request, ct);
                var result = ApiResponse<BudgetItem>.SuccessResponse("Budget item created successfully.", budgetItem);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Updates a budget item and its spend-matching rules.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The budget item with its calculated spend progress.</returns>
        [HttpPut("items/{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsWrite)]
        public async Task<IActionResult> UpdateBudgetItem(
            int id,
            [FromBody] UpdateBudgetItemRequest request,
            CancellationToken ct)
        {
            try
            {
                var budgetItem = await _budgetService.UpdateBudgetItemAsync(id, request, ct);
                var result = ApiResponse<BudgetItem>.SuccessResponse("Budget item updated successfully.", budgetItem);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Deletes a budget item.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response.</returns>
        [HttpDelete("items/{id:int}")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemsWrite)]
        public async Task<IActionResult> DeleteBudgetItem(int id, CancellationToken ct)
        {
            try
            {
                await _budgetService.DeleteBudgetItemAsync(id, ct);
                var result = ApiResponse<object>.SuccessResponse("Budget item deleted successfully.");

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Gets transactions that contribute to a budget item's spend progress.
        /// </summary>
        /// <param name="id">The budget item identifier.</param>
        /// <param name="includeLedgerTransaction">Includes the original ledger records when requested.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The transactions matched by the budget item rules.</returns>
        [HttpGet("items/{id:int}/transactions")]
        [Authorize(Policy = AuthorizationPolicies.BudgetItemTransactionsRead)]
        public async Task<IActionResult> GetBudgetItemTransactions(
            int id,
            CancellationToken ct,
            [FromQuery] bool includeLedgerTransaction = false)
        {
            try
            {
                var transactions = includeLedgerTransaction
                    ? await _budgetService.GetBudgetItemTransactionsAsync(id, includeLedgerTransaction, ct)
                    : await _budgetService.GetBudgetItemTransactionsAsync(id, ct);
                var result = ApiResponse<IReadOnlyList<BudgetTransaction>>.SuccessResponse(
                    "Budget item transactions retrieved successfully.",
                    transactions);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }
    }
}
