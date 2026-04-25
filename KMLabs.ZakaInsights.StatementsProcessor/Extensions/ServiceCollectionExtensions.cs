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
            services.AddScoped<ICapitecPdfReader, CapitecPdfReader>();
            services.AddScoped<ICapitecPdfParser, CapitecPdfParser>();
            services.AddScoped<ICapitecStatementHandler, CapitecStatementHandler>();
            services.AddScoped<ICapitecStatementImporter, CapitecStatementImporter>();
            services.AddScoped<IStatementImporter>(provider => provider.GetRequiredService<ICapitecStatementImporter>());

            // Discovery Bank
            services.AddScoped<IDiscoveryPdfReader, DiscoveryPdfReader>();
            services.AddScoped<IDiscoveryParser, DiscoveryParser>();
            services.AddScoped<IDiscoveryTransactionTypeResolver, DiscoveryTransactionTypeResolver>();
            services.AddScoped<IDiscoveryStatementImporter, DiscoveryStatementImporter>();

            return services;
        }
    }
}
