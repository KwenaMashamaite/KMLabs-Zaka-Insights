using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Insights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Provides deterministic financial insights for the authenticated user.</summary>
[Authorize]
[ApiController]
[Route("api/insights")]
public sealed class InsightsController : ControllerBase
{
    private readonly IFinancialInsightsService _service;

    /// <summary>Creates the financial insights controller.</summary>
    public InsightsController(IFinancialInsightsService service)
    {
        _service = service;
    }

    /// <summary>Evaluates the requested activity period and returns supporting financial findings.</summary>
    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] InsightRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetAsync(request, ct);
            return Ok(ApiResponse<InsightSnapshot>.SuccessResponse("Insights retrieved successfully.", result));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(exception.Message));
        }
    }

    /// <summary>Returns a bounded page of supporting transactions.</summary>
    [HttpPost("transactions")]
    public async Task<IActionResult> Transactions([FromBody] InsightTransactionRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetTransactionsAsync(request, ct);
            return Ok(ApiResponse<InsightTransactionPage>.SuccessResponse("Supporting transactions retrieved.", result));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(exception.Message));
        }
    }
}
