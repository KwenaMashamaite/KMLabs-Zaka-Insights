using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StatementsController : ControllerBase
    {
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;

        public StatementsController(ICapitecBankService capitecBankService, IDiscoveryBankService discoveryBankService)
        {
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
        }

        [HttpPost("import/capitec")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportStatement(IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only PDF files are supported.");

            using var stream = file.OpenReadStream();

            try
            {
                await _capitecBankService.ImportStatementAsync(stream, ct);
            }
            catch (DuplicateStatementRangeException ex)
            {
                return StatementRangeConflict(ex);
            }

            return Ok(new
            {
                message = "Statement imported successfully"
            });
        }

        [HttpPost("import/discovery")]
        public async Task<IActionResult> Import(IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length == 0)
                return BadRequest("File is required");

            using var stream = file.OpenReadStream();

            try
            {
                await _discoveryBankService.ImportStatementAsync(stream, ct);
            }
            catch (DuplicateStatementRangeException ex)
            {
                return StatementRangeConflict(ex);
            }

            return Ok();
        }

        private IActionResult StatementRangeConflict(DuplicateStatementRangeException ex)
        {
            return Conflict(new
            {
                message = ex.Message,
                suggestedRanges = ex.SuggestedRanges.Select(range => new
                {
                    fromDate = range.FromDate.ToString("dd MMM yyyy"),
                    toDate = range.ToDate.ToString("dd MMM yyyy")
                })
            });
        }
    }
}
