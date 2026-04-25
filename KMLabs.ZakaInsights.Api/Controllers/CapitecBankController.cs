using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for Capitec Bank.
    /// </summary>
    [ApiController]
    [Route("api/capitec-bank")]
    [StatementImportExceptionFilter]
    public class CapitecBankController : ControllerBase
    {
        private readonly ICapitecBankService _capitecBankService;
        private readonly ILogger<CapitecBankController> _logger;

        public CapitecBankController(
            ICapitecBankService capitecBankService,
            ILogger<CapitecBankController> logger)
        {
            _capitecBankService = capitecBankService;
            _logger = logger;
        }

        /// <summary>
        /// Imports an official Capitec PDF statement.
        /// </summary>
        /// <param name="file">The official Capitec PDF statement to import.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(IFormFile file, CancellationToken ct)
        {
            _logger.LogInformation("Capitec statement import requested.");

            using var stream = file.OpenReadStream();
            await _capitecBankService.ImportStatementAsync(stream, ct);

            _logger.LogInformation("Capitec statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }
    }
}
