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
        private readonly IFinancialDataService _financialDataService;

        /// <summary>
        /// Creates a new transaction categories controller.
        /// </summary>
        /// <param name="categorizationService">The service that manages transaction categories and matching rules.</param>
        /// <param name="financialDataService">The service that manages shared provider transaction categories.</param>
        public TransactionCategoriesController(
            ITransactionCategorizationService categorizationService,
            IFinancialDataService financialDataService)
        {
            _categorizationService = categorizationService;
            _financialDataService = financialDataService;
        }

        /// <summary>
        /// Gets the user's assigned icons for imported bank categories.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's assigned category icons.</returns>
        [HttpGet("bank-icons")]
        public async Task<IActionResult> GetBankCategoryIcons(CancellationToken ct)
        {
            var icons = await _categorizationService.GetBankCategoryIconsAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<BankTransactionCategoryIcon>>.SuccessResponse(
                "Bank category icons retrieved successfully.",
                icons));
        }

        /// <summary>
        /// Assigns or clears an icon without modifying the imported bank category.
        /// </summary>
        /// <param name="request">The imported category name and optional artwork identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated icon selection.</returns>
        [HttpPut("bank-icons")]
        public async Task<IActionResult> SaveBankCategoryIcon(
            [FromBody] SaveBankTransactionCategoryIconRequest request,
            CancellationToken ct)
        {
            try
            {
                var icon = await _categorizationService.SaveBankCategoryIconAsync(request, ct);
                return Ok(ApiResponse<BankTransactionCategoryIcon>.SuccessResponse(
                    "Bank category icon updated successfully.",
                    icon));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Gets custom transaction categories shared across financial providers.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's custom transaction categories.</returns>
        [HttpGet("custom")]
        public async Task<IActionResult> GetCustomCategories(CancellationToken ct)
        {
            var categories = await _financialDataService.GetCustomTransactionCategoriesAsync(ct);
            return Ok(ApiResponse<IReadOnlyList<CustomTransactionCategory>>.SuccessResponse(
                "Custom transaction categories retrieved successfully.",
                categories));
        }

        /// <summary>
        /// Creates a custom transaction category shared across financial providers.
        /// </summary>
        /// <param name="request">The category details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created custom transaction category.</returns>
        [HttpPost("custom")]
        public async Task<IActionResult> CreateCustomCategory(
            [FromBody] SaveCustomTransactionCategoryRequest request,
            CancellationToken ct)
        {
            try
            {
                var category = await _financialDataService.CreateCustomTransactionCategoryAsync(request, ct);
                return Ok(ApiResponse<CustomTransactionCategory>.SuccessResponse(
                    "Custom transaction category created successfully.",
                    category));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Renames a custom transaction category across financial providers.
        /// </summary>
        /// <param name="id">The custom category identifier.</param>
        /// <param name="request">The revised category details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated custom transaction category.</returns>
        [HttpPut("custom/{id:int}")]
        public async Task<IActionResult> UpdateCustomCategory(
            int id,
            [FromBody] SaveCustomTransactionCategoryRequest request,
            CancellationToken ct)
        {
            try
            {
                var category = await _financialDataService.UpdateCustomTransactionCategoryAsync(id, request, ct);
                return Ok(ApiResponse<CustomTransactionCategory>.SuccessResponse(
                    "Custom transaction category updated successfully.",
                    category));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Deletes a custom transaction category across financial providers.
        /// </summary>
        /// <param name="id">The custom category identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response when the category is deleted.</returns>
        [HttpDelete("custom/{id:int}")]
        public async Task<IActionResult> DeleteCustomCategory(int id, CancellationToken ct)
        {
            try
            {
                await _financialDataService.DeleteCustomTransactionCategoryAsync(id, ct);
                return Ok(ApiResponse<object>.SuccessResponse(
                    "Custom transaction category deleted successfully."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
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
        /// <param name="includeDescriptions">True to include transaction descriptions and description groups.</param>
        /// <param name="provider">Limits category-only results to a financial provider when supplied.</param>
        [HttpGet("rule-options")]
        public async Task<IActionResult> GetRuleOptions(
            CancellationToken ct,
            [FromQuery] bool includeDescriptions = true,
            [FromQuery] string? provider = null)
        {
            var options = includeDescriptions
                ? await _categorizationService.GetRuleOptionsAsync(ct)
                : await _categorizationService.GetRuleCategoryOptionsAsync(provider, ct);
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
