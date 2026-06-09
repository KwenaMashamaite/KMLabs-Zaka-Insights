using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for budget planning and tracking.
    /// </summary>
    [ApiController]
    [Route("api/budgets")]
    [Authorize]
    public sealed class BudgetsController : ControllerBase
    {
        private readonly IBudgetService _budgetService;

        public BudgetsController(IBudgetService budgetService)
        {
            _budgetService = budgetService;
        }

        /// <summary>
        /// Gets budgets.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's budgets.</returns>
        [HttpGet]
        public async Task<IActionResult> GetBudgets(CancellationToken ct)
        {
            var budgets = await _budgetService.GetBudgetsAsync(ct);
            var result = ApiResponse<IReadOnlyList<Budget>>.SuccessResponse(
                "Budgets retrieved successfully.",
                budgets);

            return Ok(result);
        }

        /// <summary>
        /// Creates a budget.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created budget.</returns>
        [HttpPost]
        public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetRequest request, CancellationToken ct)
        {
            try
            {
                var budget = await _budgetService.CreateBudgetAsync(request, ct);
                var result = ApiResponse<Budget>.SuccessResponse("Budget created successfully.", budget);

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
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated budget.</returns>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateBudget(
            int id,
            [FromBody] UpdateBudgetRequest request,
            CancellationToken ct)
        {
            try
            {
                var budget = await _budgetService.UpdateBudgetAsync(id, request, ct);
                var result = ApiResponse<Budget>.SuccessResponse("Budget updated successfully.", budget);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Deletes a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A success response when the budget has been deleted.</returns>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteBudget(int id, CancellationToken ct)
        {
            await _budgetService.DeleteBudgetAsync(id, ct);
            var result = ApiResponse<object>.SuccessResponse("Budget deleted successfully.");

            return Ok(result);
        }

        /// <summary>
        /// Gets transactions contributing to a budget.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transactions matched by the budget rules.</returns>
        [HttpGet("{id:int}/transactions")]
        public async Task<IActionResult> GetBudgetTransactions(int id, CancellationToken ct)
        {
            try
            {
                var transactions = await _budgetService.GetBudgetTransactionsAsync(id, ct);
                var result = ApiResponse<IReadOnlyList<BudgetTransaction>>.SuccessResponse(
                    "Budget transactions retrieved successfully.",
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
