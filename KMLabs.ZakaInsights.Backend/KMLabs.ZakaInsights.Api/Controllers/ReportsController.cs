using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides calculated financial reporting capabilities.
    /// </summary>
    [ApiController]
    [Route("api/reports")]
    [Authorize(Policy = AuthorizationPolicies.BudgetItemsRead)]
    public sealed class ReportsController : ControllerBase
    {
        private readonly IReportsService _reportsService;

        /// <summary>
        /// Creates a new reports controller.
        /// </summary>
        /// <param name="reportsService">The service that calculates report data.</param>
        public ReportsController(IReportsService reportsService)
        {
            _reportsService = reportsService;
        }

        /// <summary>
        /// Gets the selected-period budget report and optional period history.
        /// </summary>
        /// <param name="budgetPeriodId">The optional selected budget-period identifier.</param>
        /// <param name="budgetMonth">The optional month represented by the selected period.</param>
        /// <param name="includeHistory">Whether to include a bounded page of calculated history.</param>
        /// <param name="historyOffset">The number of newest history periods to skip.</param>
        /// <param name="historyLimit">The maximum number of history periods to include.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The calculated budget report.</returns>
        [HttpGet("budgets")]
        public async Task<IActionResult> GetBudgetReport(
            [FromQuery] int? budgetPeriodId,
            [FromQuery] DateTime? budgetMonth,
            [FromQuery] bool includeHistory,
            [FromQuery] int historyOffset = 0,
            [FromQuery] int historyLimit = 12,
            CancellationToken ct = default)
        {
            var report = await _reportsService.GetBudgetReportAsync(
                budgetPeriodId,
                budgetMonth,
                includeHistory,
                historyOffset,
                historyLimit,
                ct);
            var result = ApiResponse<BudgetReport>.SuccessResponse(
                "Budget report retrieved successfully.",
                report);

            return Ok(result);
        }
    }
}
