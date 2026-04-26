using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KMLabs.ZakaInsights.Api.Filters
{
    public sealed class AuthExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            context.Result = context.Exception switch
            {
                AuthConflictException ex => new ConflictObjectResult(ApiResponse<object>.ErrorResponse(ex.Message)),
                AuthUnauthorizedException ex => new UnauthorizedObjectResult(ApiResponse<object>.ErrorResponse(ex.Message)),
                AuthValidationException ex => new BadRequestObjectResult(ApiResponse<object>.ErrorResponse(ex.Message)),
                _ => context.Result
            };

            if (context.Result != null)
            {
                context.ExceptionHandled = true;
            }
        }
    }
}
