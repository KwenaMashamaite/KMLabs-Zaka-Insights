using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StatementsController : ControllerBase
    {
        private readonly IStatementImporter _importer;

        public StatementsController(IStatementImporter importer)
        {
            _importer = importer;
        }

        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportStatement(IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only PDF files are supported.");

            using var stream = file.OpenReadStream();

            await _importer.ImportAsync(stream, ct);

            return Ok(new
            {
                message = "Statement imported successfully"
            });
        }
    }
}
