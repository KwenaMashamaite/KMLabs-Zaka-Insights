using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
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
                case StatementImportValidationException ex:
                    context.Result = new BadRequestObjectResult(ex.Message);
                    context.ExceptionHandled = true;
                    break;

                case DuplicateStatementRangeException ex:
                    context.Result = new ConflictObjectResult(new
                    {
                        message = ex.Message,
                        suggestedRanges = ex.SuggestedRanges.Select(range => new
                        {
                            fromDate = range.FromDate.ToString("dd MMM yyyy"),
                            toDate = range.ToDate.ToString("dd MMM yyyy")
                        })
                    });
                    context.ExceptionHandled = true;
                    break;
            }
        }
    }
}
