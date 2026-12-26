using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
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
        private readonly IDocumentService _documentService;

        /// <summary>
        /// Creates a new documents controller.
        /// </summary>
        /// <param name="documentGenerationService">The service that provides generated documents.</param>
        /// <param name="documentService">The service that provides retained documents.</param>
        public DocumentsController(
            IDocumentGenerationService documentGenerationService,
            IDocumentService documentService)
        {
            _documentGenerationService = documentGenerationService;
            _documentService = documentService;
        }

        /// <summary>
        /// Gets the documents available to the signed-in user.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The available document metadata.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAvailable(CancellationToken ct)
        {
            var generatedDocuments = await _documentGenerationService.GetAvailableDocumentsAsync(ct);
            var storedDocuments = await _documentService.GetStoredDocumentsAsync(ct);
            var documents = generatedDocuments
                .Concat(storedDocuments.Select(ToDocumentInfo))
                .OrderByDescending(document => document.PeriodEnd)
                .ThenBy(document => document.Name)
                .ToList();
            var result = ApiResponse<IReadOnlyList<GeneratedDocumentInfo>>.SuccessResponse(
                "Documents retrieved successfully.",
                documents);

            return Ok(result);
        }

        private static GeneratedDocumentInfo ToDocumentInfo(StoredDocumentInfo document)
        {
            var kind = document.DocumentType switch
            {
                DocumentType.PaySlip => DocumentKind.PaySlip,
                DocumentType.CarFinanceStatement => DocumentKind.CarFinanceStatement,
                _ => DocumentKind.Statement
            };
            var label = kind switch { DocumentKind.PaySlip => "Payslip", DocumentKind.CarFinanceStatement => "Car finance statement", _ => "Statement" };
            var month = document.DocumentMonth.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
            var name = $"{label} | {month}";
            var periodStart = document.PeriodStart ?? new DateTime(
                document.DocumentMonth.Year,
                document.DocumentMonth.Month,
                1);
            var periodEnd = document.PeriodEnd ?? periodStart.AddMonths(1).AddDays(-1);
            var description = kind is DocumentKind.Statement or DocumentKind.CarFinanceStatement
                ? FormatStatementDescription(
                    document.Provider,
                    document.PeriodStart,
                    document.PeriodEnd,
                    periodStart)
                : $"{document.Provider} · {document.DocumentMonth:MMMM yyyy}";

            return new GeneratedDocumentInfo(
                document.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                name,
                description,
                document.FileName,
                document.ContentType,
                periodStart,
                periodEnd,
                kind,
                IsStored: true)
            {
                DocumentMonth = document.DocumentMonth,
                Provider = document.Provider,
                AccountType = document.AccountType,
                AccountLastFour = document.AccountLastFour
            };
        }

        private static string FormatStatementDescription(
            string provider,
            DateTime? periodStart,
            DateTime? periodEnd,
            DateTime fallbackStart)
        {
            if (!periodStart.HasValue || !periodEnd.HasValue)
            {
                var month = fallbackStart.ToString(
                    "MMMM yyyy",
                    System.Globalization.CultureInfo.InvariantCulture);
                return $"{provider} · {month}";
            }

            var from = periodStart.Value.ToString(
                "dd MMM yyyy",
                System.Globalization.CultureInfo.InvariantCulture);
            var to = periodEnd.Value.ToString(
                "dd MMM yyyy",
                System.Globalization.CultureInfo.InvariantCulture);
            return $"{provider} · {from} - {to}";
        }

        /// <summary>
        /// Gets a generated document for viewing or download.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <param name="download">Whether the browser should download the document.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The generated document file.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Generate(
            string id,
            [FromQuery] bool download,
            CancellationToken ct = default)
        {
            try
            {
                var document = await _documentGenerationService.GenerateAsync(id, ct);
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
        /// Gets a stored source document for viewing or download.
        /// </summary>
        /// <param name="documentId">The stored document identifier.</param>
        /// <param name="download">Whether the browser should download the document.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The stored document file.</returns>
        [HttpGet("stored/{documentId:int}")]
        public async Task<IActionResult> GetStored(
            int documentId,
            [FromQuery] bool download,
            CancellationToken ct = default)
        {
            try
            {
                var document = await _documentService.GetAsync(documentId, ct);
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
        /// Queues a selected document for delivery to the signed-in user's registered address.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <param name="deliveryService">The service that validates and queues document delivery.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>An accepted response when background email delivery is queued.</returns>
        [HttpPost("{id}/email")]
        public async Task<IActionResult> Email(
            string id,
            [FromServices] IBudgetDocumentDeliveryService deliveryService,
            CancellationToken ct = default)
        {
            try
            {
                await deliveryService.QueueAsync(id, ct);
                return Accepted(ApiResponse<bool>.SuccessResponse(
                    "The document will be sent to your registered email address shortly.",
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

        /// <summary>
        /// Queues a non-persisted progress report for the signed-in user's active budget.
        /// </summary>
        /// <param name="deliveryService">The service that validates and queues report delivery.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>An accepted response when background report delivery is queued.</returns>
        [HttpPost("budget/current/email")]
        public async Task<IActionResult> EmailCurrentBudget(
            [FromServices] IBudgetDocumentDeliveryService deliveryService,
            CancellationToken ct = default)
        {
            try
            {
                await deliveryService.QueueCurrentAsync(ct);
                return Accepted(ApiResponse<bool>.SuccessResponse(
                    "Your budget progress report will be sent to your registered email address shortly.",
                    true));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }
    }
}
