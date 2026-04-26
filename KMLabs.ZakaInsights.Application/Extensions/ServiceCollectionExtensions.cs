using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.StatementsImporter.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.Application.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDataAccess(configuration);
            services.AddStatementImporter();

            // Application services
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IVerificationCodeService, VerificationCodeService>();
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            services.AddScoped<IDiscoveryBankService, DiscoveryBankService>();
            services.AddScoped<ICapitecBankService, CapitecBankService>();

            return services;
        }
    }
}
