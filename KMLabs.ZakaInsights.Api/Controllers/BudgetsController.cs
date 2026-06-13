using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides budget planning and spend tracking capabilities.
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
        /// Budget plans with spend progress.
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
        /// Salary allocations available for budget planning.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's salary allocations.</returns>
        [HttpGet("salaries")]
        public async Task<IActionResult> GetSalaries(CancellationToken ct)
        {
            var salaries = await _budgetService.GetSalariesAsync(ct);
            var result = ApiResponse<IReadOnlyList<BudgetSalary>>.SuccessResponse(
                "Budget salaries retrieved successfully.",
                salaries);

            return Ok(result);
        }

        /// <summary>
        /// A salary allocation used to constrain budget planning.
        /// </summary>
        /// <param name="request">The salary details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created salary allocations.</returns>
        [HttpPost("salaries")]
        public async Task<IActionResult> CreateSalary(
            [FromBody] CreateBudgetSalaryRequest request,
            CancellationToken ct)
        {
            try
            {
                var salaries = await _budgetService.CreateSalaryAsync(request, ct);
                var result = ApiResponse<IReadOnlyList<BudgetSalary>>.SuccessResponse(
                    "Budget salary created successfully.",
                    salaries);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// A revised salary allocation used for budget planning.
        /// </summary>
        /// <param name="id">The salary allocation identifier.</param>
        /// <param name="request">The salary details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The revised salary allocations.</returns>
        [HttpPut("salaries/{id:int}")]
        public async Task<IActionResult> UpdateSalary(
            int id,
            [FromBody] UpdateBudgetSalaryRequest request,
            CancellationToken ct)
        {
            try
            {
                var salaries = await _budgetService.UpdateSalaryAsync(id, request, ct);
                var result = ApiResponse<IReadOnlyList<BudgetSalary>>.SuccessResponse(
                    "Budget salary updated successfully.",
                    salaries);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Provider-specific transaction values used for budget matching.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transaction values available for budget matching.</returns>
        [HttpGet("rule-options")]
        [HttpPost("rule-options")]
        public async Task<IActionResult> GetRuleOptions(CancellationToken ct)
        {
            var options = await _budgetService.GetRuleOptionsAsync(ct);
            var result = ApiResponse<IReadOnlyList<BudgetRuleOptions>>.SuccessResponse(
                "Budget rule options retrieved successfully.",
                options);

            return Ok(result);
        }

        /// <summary>
        /// A budget plan defined by spend-matching rules.
        /// </summary>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget with its calculated spend progress.</returns>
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
        /// A revised budget plan and its spend-matching rules.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="request">The budget details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The budget with its calculated spend progress.</returns>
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
        /// Budget plan removal.
        /// </summary>
        /// <param name="id">The budget identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A success response.</returns>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteBudget(int id, CancellationToken ct)
        {
            try
            {
                await _budgetService.DeleteBudgetAsync(id, ct);
                var result = ApiResponse<object>.SuccessResponse("Budget deleted successfully.");

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Transactions that contribute to a budget's spend progress.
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
