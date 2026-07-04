using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides user-defined transaction categorization capabilities.
    /// </summary>
    [ApiController]
    [Route("api/transaction-categories")]
    [Authorize]
    public sealed class TransactionCategoriesController : ControllerBase
    {
        private readonly ITransactionCategorizationService _categorizationService;

        /// <summary>
        /// Creates a new transaction categories controller.
        /// </summary>
        /// <param name="categorizationService">The service that manages transaction categories and matching rules.</param>
        public TransactionCategoriesController(ITransactionCategorizationService categorizationService)
        {
            _categorizationService = categorizationService;
        }

        /// <summary>
        /// Gets transaction categories owned by the signed-in user.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's transaction categories.</returns>
        [HttpGet]
        public async Task<IActionResult> GetCategories(CancellationToken ct)
        {
            var categories = await _categorizationService.GetCategoriesAsync(ct);
            var result = ApiResponse<IReadOnlyList<TransactionCategory>>.SuccessResponse(
                "Transaction categories retrieved successfully.",
                categories);

            return Ok(result);
        }

        /// <summary>
        /// Gets assignment rules represented by a transaction category hierarchy.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The effective category rules.</returns>
        [HttpGet("{id:int}/effective-rules")]
        public async Task<IActionResult> GetEffectiveRules(int id, CancellationToken ct)
        {
            var rules = await _categorizationService.GetEffectiveRulesAsync(id, ct);
            var result = ApiResponse<IReadOnlyList<TransactionCategoryRule>>.SuccessResponse(
                "Transaction category rules retrieved successfully.",
                rules);

            return Ok(result);
        }

        /// <summary>
        /// Gets transactions assigned to a category.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="filter">The transaction filters to apply.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The matching transactions and summary values.</returns>
        [HttpPost("{id:int}/transactions/query")]
        public async Task<IActionResult> QueryTransactions(
            int id,
            [FromBody] ZInTransactionFilter filter,
            CancellationToken ct)
        {
            var queryResult = await _categorizationService.QueryTransactionsAsync(id, filter, ct);
            var result = ApiResponse<ZInTransactionQueryResult>.SuccessResponse(
                "Transaction category transactions retrieved successfully.",
                queryResult);

            return Ok(result);
        }

        /// <summary>
        /// Gets provider-specific transaction values used for category rules.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The values available for category rules.</returns>
        [HttpGet("rule-options")]
        public async Task<IActionResult> GetRuleOptions(CancellationToken ct)
        {
            var options = await _categorizationService.GetRuleOptionsAsync(ct);
            var result = ApiResponse<IReadOnlyList<TransactionCategoryRuleOptions>>.SuccessResponse(
                "Transaction category rule options retrieved successfully.",
                options);

            return Ok(result);
        }

        /// <summary>
        /// Creates a transaction category with assignment rules.
        /// </summary>
        /// <param name="request">The category details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The saved category.</returns>
        [HttpPost]
        public async Task<IActionResult> CreateCategory(
            [FromBody] SaveTransactionCategoryRequest request,
            CancellationToken ct)
        {
            try
            {
                var category = await _categorizationService.CreateCategoryAsync(request, ct);
                var result = ApiResponse<TransactionCategory>.SuccessResponse(
                    "Transaction category created successfully.",
                    category);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Updates a transaction category and its assignment rules.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="request">The category details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The saved category.</returns>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateCategory(
            int id,
            [FromBody] SaveTransactionCategoryRequest request,
            CancellationToken ct)
        {
            try
            {
                var category = await _categorizationService.UpdateCategoryAsync(id, request, ct);
                var result = ApiResponse<TransactionCategory>.SuccessResponse(
                    "Transaction category updated successfully.",
                    category);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Deletes a transaction category.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response.</returns>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
        {
            await _categorizationService.DeleteCategoryAsync(id, ct);
            var result = ApiResponse<object>.SuccessResponse("Transaction category deleted successfully.");

            return Ok(result);
        }
    }
}
