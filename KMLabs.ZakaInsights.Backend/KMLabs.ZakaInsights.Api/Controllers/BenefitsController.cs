using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DTOs.Benefits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>
/// Provides import operations for employer-provided benefits.
/// </summary>
[ApiController]
[Route("api/benefits")]
[Authorize]
[StatementImportExceptionFilter]
public sealed class BenefitsController : ControllerBase
{
    private readonly IDocumentRetentionService _documentRetentionService;
    private readonly IBenefitsService _benefitsService;
    private readonly ILogger<BenefitsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitsController"/> class.
    /// </summary>
    /// <param name="documentRetentionService">The service that imports and retains source documents.</param>
    /// <param name="benefitsService">The service that manages benefit data for the current user.</param>
    /// <param name="logger">The logger used for import diagnostics.</param>
    public BenefitsController(
        IDocumentRetentionService documentRetentionService,
        IBenefitsService benefitsService,
        ILogger<BenefitsController> logger)
    {
        _documentRetentionService = documentRetentionService;
        _benefitsService = benefitsService;
        _logger = logger;
    }

    /// <summary>
    /// Gets the current user's petrol cards and imported statement history.
    /// </summary>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The petrol cards supplied by every supported provider.</returns>
    [HttpGet("petrol-card")]
    public async Task<IActionResult> GetPetrolCards(CancellationToken ct)
    {
        var cards = await _benefitsService.GetPetrolCardsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<PetrolCardBenefit>>.SuccessResponse(
            "Petrol cards retrieved successfully.",
            cards));
    }

    /// <summary>
    /// Updates the employer-funded monthly limit for a petrol card.
    /// </summary>
    /// <param name="provider">The provider that owns the petrol card.</param>
    /// <param name="id">The provider-owned petrol-card identifier.</param>
    /// <param name="request">The new recurring company limit.</param>
    /// <param name="ct">A token used to cancel the update.</param>
    /// <returns>A confirmation that the company limit was updated.</returns>
    [HttpPut("petrol-card/{provider}/{id:int}/limit")]
    public async Task<IActionResult> UpdatePetrolCardLimit(
        string provider,
        int id,
        UpdatePetrolCardLimitRequest request,
        CancellationToken ct)
    {
        try
        {
            await _benefitsService.UpdatePetrolCardLimitAsync(provider, id, request.CompanyLimit, ct);
            return Ok(ApiResponse<PetrolCardLimit>.SuccessResponse(
                "Company limit updated successfully.",
                new PetrolCardLimit(provider, id, request.CompanyLimit)));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Imports an official benefit statement for the current user.
    /// </summary>
    /// <param name="benefit">The selected benefit category.</param>
    /// <param name="provider">The provider that issued the statement.</param>
    /// <param name="file">The official PDF statement to import.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>A success response when the benefit statement has been imported and retained.</returns>
    [HttpPost("{benefit}/import/{provider}")]
    [Consumes("multipart/form-data")]
    [ValidateUploadedFile(".pdf")]
    public async Task<IActionResult> Import(
        string benefit,
        string provider,
        IFormFile file,
        CancellationToken ct)
    {
        _logger.LogInformation(
            "Benefit import requested for benefit {Benefit} and provider {Provider}.",
            benefit,
            provider);

        try
        {
            using var stream = file.OpenReadStream();
            await _documentRetentionService.ImportBenefitAsync(
                stream,
                benefit,
                provider,
                file.FileName,
                file.ContentType,
                ct);

            _logger.LogInformation(
                "Benefit import completed for benefit {Benefit} and provider {Provider}.",
                benefit,
                provider);
            return Ok(ApiResponse<object>.SuccessResponse("Benefit statement imported successfully."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
        }
        catch (BenefitImportValidationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }
}
