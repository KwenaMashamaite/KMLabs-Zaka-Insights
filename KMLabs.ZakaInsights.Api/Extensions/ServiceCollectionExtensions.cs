using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            services.AddScoped<ICurrentUserContext, HttpContextCurrentUserContext>();
            services.AddScoped<IAuthPasswordHasher, AspNetAuthPasswordHasher>();
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();

            return services;
        }
    }
}
