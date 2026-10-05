using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KMLabs.ZakaInsights.Api.Filters
{
    public class StatementImportExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            switch (context.Exception)
            {
                case DocumentPasswordRequiredException ex:
                    context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse(ex.Message));
                    context.ExceptionHandled = true;
                    break;

                case StatementImportValidationException ex:
                    context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse(ex.Message));
                    context.ExceptionHandled = true;
                    break;

                case BenefitImportValidationException ex:
                    context.Result = new BadRequestObjectResult(ApiResponse<object>.ErrorResponse(ex.Message));
                    context.ExceptionHandled = true;
                    break;

                case DuplicateStatementRangeException ex:
                    context.Result = new ConflictObjectResult(ApiResponse<object>.ErrorResponse(ex.Message, new
                    {
                        suggestedRanges = ex.SuggestedRanges.Select(range => new
                        {
                            fromDate = range.FromDate.ToString("dd MMM yyyy"),
                            toDate = range.ToDate.ToString("dd MMM yyyy")
                        })
                    }));
                    context.ExceptionHandled = true;
                    break;
            }
        }
    }
}
