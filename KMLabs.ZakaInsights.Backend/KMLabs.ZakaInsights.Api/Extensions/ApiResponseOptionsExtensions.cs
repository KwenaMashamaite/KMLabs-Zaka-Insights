using KMLabs.ZakaInsights.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    public static class ApiResponseOptionsExtensions
    {
        public static IServiceCollection AddApiResponseOptions(this IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(item => item.Value?.Errors.Count > 0)
                        .ToDictionary(
                            item => item.Key,
                            item => item.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

                    var result = ApiResponse<object>.ErrorResponse("The request is invalid.", errors);
                    return new BadRequestObjectResult(result);
                };
            });

            return services;
        }
    }
}
