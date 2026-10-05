using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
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
    private readonly ILogger<BenefitsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitsController"/> class.
    /// </summary>
    /// <param name="documentRetentionService">The service that imports and retains source documents.</param>
    /// <param name="logger">The logger used for import diagnostics.</param>
    public BenefitsController(
        IDocumentRetentionService documentRetentionService,
        ILogger<BenefitsController> logger)
    {
        _documentRetentionService = documentRetentionService;
        _logger = logger;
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
