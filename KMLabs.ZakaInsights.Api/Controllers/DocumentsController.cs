using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides access to the signed-in user's documents.
    /// </summary>
    [ApiController]
    [Route("api/documents")]
    [Authorize]
    public sealed class DocumentsController : ControllerBase
    {
        private readonly IDocumentGenerationService _documentGenerationService;

        /// <summary>
        /// Creates a new documents controller.
        /// </summary>
        /// <param name="documentGenerationService">The service that provides generated documents.</param>
        public DocumentsController(IDocumentGenerationService documentGenerationService)
        {
            _documentGenerationService = documentGenerationService;
        }

        /// <summary>
        /// Gets the documents available to the signed-in user.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The available document metadata.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAvailable(CancellationToken ct)
        {
            var documents = await _documentGenerationService.GetAvailableDocumentsAsync(ct);
            var result = ApiResponse<IReadOnlyList<GeneratedDocumentInfo>>.SuccessResponse(
                "Documents retrieved successfully.",
                documents);

            return Ok(result);
        }

        /// <summary>
        /// Gets a generated document for viewing or download.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <param name="download">Whether the browser should download the document.</param>
        /// <param name="reportType">The report template to generate.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The generated document file.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Generate(
            string id,
            [FromQuery] bool download,
            [FromQuery] BudgetReportType reportType = BudgetReportType.Standard,
            CancellationToken ct = default)
        {
            try
            {
                var document = await _documentGenerationService.GenerateAsync(id, reportType, ct);
                var disposition = download ? "attachment" : "inline";
                Response.Headers.ContentDisposition = $"{disposition}; filename=\"{document.FileName}\"";

                return File(document.Content, document.ContentType);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Emails a selected document to the signed-in user's registered address.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <param name="deliveryService">The service that generates and emails the document.</param>
        /// <param name="reportSelection">The report attachments to email.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A successful response when the email is sent.</returns>
        [HttpPost("{id}/email")]
        public async Task<IActionResult> Email(
            string id,
            [FromServices] IBudgetDocumentDeliveryService deliveryService,
            [FromQuery] BudgetDocumentDeliveryReportSelection reportSelection =
                BudgetDocumentDeliveryReportSelection.Standard,
            CancellationToken ct = default)
        {
            try
            {
                await deliveryService.DeliverAsync(id, reportSelection, ct);
                return Ok(ApiResponse<bool>.SuccessResponse(
                    "The document was sent to your registered email address.",
                    true));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }
    }
}
