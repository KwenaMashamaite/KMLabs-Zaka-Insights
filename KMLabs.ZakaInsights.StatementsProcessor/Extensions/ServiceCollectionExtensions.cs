using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.StatementsImporter.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddStatementImporter(this IServiceCollection services)
        {
            // Capitec Bank
            services.AddScoped<CapitecPdfReader>();
            services.AddScoped<CapitecPdfParser>();
            services.AddScoped<CapitecStatementHandler>();
            services.AddScoped<IStatementImporter, CapitecStatementImporter>();

            // Discovery Bank
            services.AddScoped<DiscoveryPdfReader>();
            services.AddScoped<DiscoveryParser>();
            services.AddScoped<DiscoveryTransactionTypeResolver>();
            services.AddScoped<DiscoveryStatementImporter>();

            return services;
        }
    }
}
