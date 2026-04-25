using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for Discovery Bank.
    /// </summary>
    [ApiController]
    [Route("api/discovery-bank")]
    [StatementImportExceptionFilter]
    public class DiscoveryBankController : ControllerBase
    {
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ILogger<DiscoveryBankController> _logger;

        public DiscoveryBankController(
            IDiscoveryBankService discoveryBankService,
            ILogger<DiscoveryBankController> logger)
        {
            _discoveryBankService = discoveryBankService;
            _logger = logger;
        }

        /// <summary>
        /// Imports an official Discovery Bank PDF statement.
        /// </summary>
        /// <param name="file">The official Discovery Bank PDF statement to import.</param>
        /// <param name="ct">A token used to cancel the import request.</param>
        /// <returns>A success response when the statement is accepted for import.</returns>
        [HttpPost("statements/import/pdf")]
        [Consumes("multipart/form-data")]
        [ValidateUploadedFile(".pdf")]
        public async Task<IActionResult> ImportStatementPdf(IFormFile file, CancellationToken ct)
        {
            _logger.LogInformation("Discovery statement import requested.");

            using var stream = file.OpenReadStream();
            await _discoveryBankService.ImportStatementAsync(stream, ct);

            _logger.LogInformation("Discovery statement import completed.");

            var result = ApiResponse<object>.SuccessResponse("Statement imported successfully.");
            return Ok(result);
        }
    }
}
