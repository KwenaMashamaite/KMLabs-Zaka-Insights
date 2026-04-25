using KMLabs.ZakaInsights.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KMLabs.ZakaInsights.Api.Filters
{
    public class ValidateUploadedFileAttribute : ActionFilterAttribute
    {
        private readonly string _parameterName;
        private readonly string[] _allowedExtensions;

        public ValidateUploadedFileAttribute(params string[] allowedExtensions)
        {
            _parameterName = "file";
            _allowedExtensions = allowedExtensions
                .Select(NormalizeExtension)
                .ToArray();
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ActionArguments.TryGetValue(_parameterName, out var value) || value is not IFormFile file)
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse("No file uploaded."));
                return;
            }

            if (file.Length == 0)
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse("No file uploaded."));
                return;
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse($"Unsupported file type. Supported types: {FormatAllowedExtensions()}."));
                return;
            }

            extension = NormalizeExtension(extension);
            if (!_allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse($"Unsupported file type '{extension}'. Supported types: {FormatAllowedExtensions()}."));
            }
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
