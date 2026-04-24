using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StatementsController : ControllerBase
    {
        private readonly IStatementImporter _capitecBankImporter;
        private readonly DiscoveryStatementImporter _discoveryBankImporter;

        public StatementsController(IStatementImporter capitecBankImporter, DiscoveryStatementImporter discoveryBankImporter)
        {
            _capitecBankImporter = capitecBankImporter;
            _discoveryBankImporter = discoveryBankImporter;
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

            await _capitecBankImporter.ImportAsync(stream, ct);    

            return Ok(new
            {
                message = "Statement imported successfully"
            });
        }

        [HttpPost("import/discovery")]
        public async Task<IActionResult> Import(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("File is required");

            using var stream = file.OpenReadStream();

            try
            {
                await _discoveryBankImporter.ImportAsync(stream);
            }
            catch (DuplicateDiscoveryStatementException ex)
            {
                return Conflict(new
                {
                    message = ex.Message
                });
            }

            return Ok();
        }

    }
}
