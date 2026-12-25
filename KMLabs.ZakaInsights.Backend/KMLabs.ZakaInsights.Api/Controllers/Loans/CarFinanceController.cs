using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Loans.CarFinance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers.Loans;

/// <summary>Imports and reads the signed-in user's car finance statements.</summary>
[ApiController]
[Authorize]
[Route("api/loans/car-finance")]
[StatementImportExceptionFilter]
public sealed class CarFinanceController : ControllerBase
{
    private readonly ICarFinanceDocumentImportService _import;
    private readonly ICarFinanceService _finance;

    public CarFinanceController(ICarFinanceDocumentImportService import, ICarFinanceService finance)
    {
        _import = import;
        _finance = finance;
    }

    [HttpPost("import/{provider}")]
    [Consumes("multipart/form-data")]
    [ValidateUploadedFile(".pdf")]
    public async Task<IActionResult> Import(string provider, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await _import.ImportAsync(stream, provider, file.FileName, file.ContentType, ct);
        return Ok(ApiResponse<object>.SuccessResponse("Car finance statement imported successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> GetAccounts(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<ZInCarFinanceAccount>>.SuccessResponse(
            "Car finance agreements retrieved successfully.", await _finance.GetAccountsAsync(ct)));
    }

    [HttpGet("{accountId:int}/statements")]
    public async Task<IActionResult> GetStatements(int accountId, CancellationToken ct)
    {
        try
        {
            return Ok(ApiResponse<IReadOnlyList<ZInCarFinanceStatement>>.SuccessResponse(
                "Car finance statements retrieved successfully.", await _finance.GetStatementsAsync(accountId, ct)));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    [HttpGet("statements/{statementId:int}/transactions")]
    public async Task<IActionResult> GetTransactions(int statementId, CancellationToken ct)
    {
        try
        {
            return Ok(ApiResponse<IReadOnlyList<ZInCarFinanceTransaction>>.SuccessResponse(
                "Car finance transactions retrieved successfully.", await _finance.GetTransactionsAsync(statementId, ct)));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }
}
