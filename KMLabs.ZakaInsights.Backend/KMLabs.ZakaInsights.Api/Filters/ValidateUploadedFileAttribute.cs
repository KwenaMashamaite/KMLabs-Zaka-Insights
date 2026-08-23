using KMLabs.ZakaInsights.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KMLabs.ZakaInsights.Api.Filters
{
    public class ValidateUploadedFileAttribute : ActionFilterAttribute
    {
        private readonly string[] _allowedExtensions;

        public string ParameterName { get; init; } = "file";

        public ValidateUploadedFileAttribute(params string[] allowedExtensions)
        {
            _allowedExtensions = allowedExtensions
                .Select(NormalizeExtension)
                .ToArray();
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ActionArguments.TryGetValue(ParameterName, out var value) || value is null)
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse("No file uploaded."));
                return;
            }

            var files = value switch
            {
                IFormFile file => [file],
                IEnumerable<IFormFile> uploadedFiles => uploadedFiles.ToList(),
                _ => []
            };

            if (files.Count == 0)
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse("No file uploaded."));
                return;
            }

            foreach (var file in files)
            {
                var validationResult = ValidateFile(file);
                if (validationResult != null)
                {
                    context.Result = validationResult;
                    return;
                }
            }
        }

        private IActionResult? ValidateFile(IFormFile file)
        {
            if (file.Length == 0)
            {
                return new BadRequestObjectResult(ApiResponse<object>.ErrorResponse("No file uploaded."));
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                return new BadRequestObjectResult(ApiResponse<object>.ErrorResponse($"Unsupported file type. Supported types: {FormatAllowedExtensions()}."));
            }

            extension = NormalizeExtension(extension);
            if (!_allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                return new BadRequestObjectResult(ApiResponse<object>.ErrorResponse($"Unsupported file type '{extension}'. Supported types: {FormatAllowedExtensions()}."));
            }

            return null;
        }

        private static string NormalizeExtension(string extension)
        {
            return extension.StartsWith(".", StringComparison.Ordinal)
                ? extension
                : $".{extension}";
        }

        private string FormatAllowedExtensions()
        {
            return string.Join(", ", _allowedExtensions.Select(extension => extension.TrimStart('.')));
        }
    }
}
