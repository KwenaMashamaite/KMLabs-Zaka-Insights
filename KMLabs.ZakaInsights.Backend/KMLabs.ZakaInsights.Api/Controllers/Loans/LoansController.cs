using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers.Loans
{
    /// <summary>
    /// Provides loan and credit information computed from imported financial statements.
    /// </summary>
    [ApiController]
    [Route("api/loans")]
    [Authorize]
    public sealed class LoansController : ControllerBase
    {
        private readonly ILoanService _loanService;

        /// <summary>
        /// Creates a new loans controller.
        /// </summary>
        /// <param name="loanService">The loan and credit information service.</param>
        public LoansController(ILoanService loanService)
        {
            _loanService = loanService;
        }

        /// <summary>
        /// Gets the current user's debt total and category breakdown.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The debt overview across all implemented loan categories.</returns>
        [HttpGet]
        public async Task<IActionResult> GetOverview(CancellationToken ct)
        {
            var overview = await _loanService.GetOverviewAsync(ct);
            var response = ApiResponse<ZInLoanOverview>.SuccessResponse(
                "Loan overview retrieved successfully.",
                overview);

            return Ok(response);
        }

        /// <summary>
        /// Gets the current user's latest credit-card positions and combined totals.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The latest credit-card overview derived from imported statements.</returns>
        [HttpGet("credit-cards")]
        public async Task<IActionResult> GetCreditCards(CancellationToken ct)
        {
            var overview = await _loanService.GetCreditCardOverviewAsync(ct);
            var response = ApiResponse<ZInCreditCardOverview>.SuccessResponse(
                "Credit-card information retrieved successfully.",
                overview);

            return Ok(response);
        }
    }
}
