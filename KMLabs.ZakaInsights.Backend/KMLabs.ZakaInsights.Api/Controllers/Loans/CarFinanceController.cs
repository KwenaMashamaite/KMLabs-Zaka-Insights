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

    /// <summary>Initializes the controller for importing and retrieving car finance data.</summary>
    /// <param name="import">The authenticated document import service.</param>
    /// <param name="finance">The service providing owner-scoped finance information.</param>
    public CarFinanceController(ICarFinanceDocumentImportService import, ICarFinanceService finance)
    {
        _import = import;
        _finance = finance;
    }

    /// <summary>Imports a PDF statement from a supported car finance provider.</summary>
    /// <param name="provider">The finance provider identifier.</param>
    /// <param name="file">The uploaded PDF statement.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A success response after processing, or an error response for an invalid file, unsupported statement or missing document password.</returns>
    [HttpPost("import/{provider}")]
    [Consumes("multipart/form-data")]
    [ValidateUploadedFile(".pdf")]
    public async Task<IActionResult> Import(string provider, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        await _import.ImportAsync(stream, provider, file.FileName, file.ContentType, ct);
        return Ok(ApiResponse<object>.SuccessResponse("Car finance statement imported successfully."));
    }

    /// <summary>Retrieves the authenticated user's finance agreements and their latest reported positions.</summary>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A success response containing the agreements with masked account references.</returns>
    [HttpGet]
    public async Task<IActionResult> GetAccounts(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<ZInCarFinanceAccount>>.SuccessResponse(
            "Car finance agreements retrieved successfully.", await _finance.GetAccountsAsync(ct)));
    }

    /// <summary>Retrieves imported statements for an agreement owned by the authenticated user.</summary>
    /// <param name="accountId">The internal finance agreement identifier.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A success response with the statement history, or not found if the agreement is unavailable to the user.</returns>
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

    /// <summary>Retrieves the transactions reported on an owned finance statement.</summary>
    /// <param name="statementId">The internal statement identifier.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A success response with the ordered transactions, or not found if the statement is unavailable to the user.</returns>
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
