using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DTOs.Salary;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides salary import and query operations.
    /// </summary>
    [ApiController]
    [Route("api/salary")]
    [Authorize]
    public sealed class SalaryController : ControllerBase
    {
        private readonly ISalaryService _salaryService;
        private readonly IDocumentRetentionService _documentRetentionService;
        private readonly IDocumentService _documentService;
        private readonly ILogger<SalaryController> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SalaryController"/> class.
        /// </summary>
        /// <param name="salaryService">The salary service.</param>
        /// <param name="documentRetentionService">The service that imports and retains source documents.</param>
        /// <param name="documentService">The service that deletes retained documents.</param>
        /// <param name="logger">The logger.</param>
        public SalaryController(
            ISalaryService salaryService,
            IDocumentRetentionService documentRetentionService,
            IDocumentService documentService,
            ILogger<SalaryController> logger)
        {
            _salaryService = salaryService;
            _documentRetentionService = documentRetentionService;
            _documentService = documentService;
            _logger = logger;
        }

        /// <summary>
        /// Gets imported payslips for the current user.
        /// </summary>
        /// <param name="search">The optional search value.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported payslips.</returns>
        [HttpGet("payslips")]
        public async Task<IActionResult> GetPaySlips([FromQuery] string? search, CancellationToken ct)
        {
            var paySlips = await _salaryService.GetPaySlipsAsync(search, ct);
            return Ok(ApiResponse<IReadOnlyList<PaySlip>>.SuccessResponse("Payslips retrieved successfully.", paySlips));
        }

        /// <summary>
        /// Imports a payslip for the current user.
        /// </summary>
        /// <param name="provider">The payslip provider.</param>
        /// <param name="file">The uploaded payslip document.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        /// <returns>The import result.</returns>
        [HttpPost("payslips/import/{provider}")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportPaySlip(
            string provider,
            IFormFile file,
            CancellationToken ct)
        {
            _logger.LogInformation("Payslip import requested for provider {Provider}.", provider);

            try
            {
                using var stream = file.OpenReadStream();
                await _documentRetentionService.ImportPaySlipAsync(stream, provider, file.FileName, file.ContentType, ct);

                _logger.LogInformation("Payslip import completed for provider {Provider}.", provider);
                return Ok(ApiResponse<object>.SuccessResponse("Payslip imported successfully."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
            catch (StatementImportValidationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Deletes an imported payslip for the current user.
        /// </summary>
        /// <param name="id">The payslip identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A confirmation that the payslip was deleted.</returns>
        [HttpDelete("payslips/{id:int}")]
        public async Task<IActionResult> DeletePaySlip(int id, CancellationToken ct)
        {
            var paySlip = (await _salaryService.GetPaySlipsAsync(null, ct))
                .FirstOrDefault(item => item.Id == id);
            await _salaryService.DeletePaySlipAsync(id, ct);
            if (paySlip?.DocumentId is { } documentId)
            {
                await _documentService.DeleteAsync([documentId], ct);
            }

            return Ok(ApiResponse<object>.SuccessResponse("Payslip deleted successfully."));
        }
    }
}
