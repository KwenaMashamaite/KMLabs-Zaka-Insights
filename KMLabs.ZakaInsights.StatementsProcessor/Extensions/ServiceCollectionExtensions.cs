using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Importers;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Importers;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using KMLabs.ZakaInsights.StatementsImporter.Services;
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
            services.AddScoped<IStatementImporter, CapitecPdfStatementImporter>();

            // Discovery Bank
            services.AddScoped<IDiscoveryPdfReader, DiscoveryPdfReader>();
            services.AddScoped<IDiscoveryPdfParser, DiscoveryPdfParser>();
            services.AddScoped<IDiscoveryCsvTransactionParser, DiscoveryCsvTransactionParser>();
            services.AddScoped<IStatementImporter, DiscoveryPdfStatementImporter>();
            services.AddScoped<IStatementImporter, DiscoveryCsvTransactionImporter>();

            // General services
            services.AddScoped<IStatementImportService>(sp =>
                new StatementImportService(sp.GetRequiredService<IEnumerable<IStatementImporter>>())
            );

            return services;
        }
    }
}
