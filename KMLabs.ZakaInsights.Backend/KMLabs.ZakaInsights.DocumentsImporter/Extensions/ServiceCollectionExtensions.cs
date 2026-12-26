using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Mapping;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Services;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Services;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Services;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.DocumentsImporter.Extensions
{
    /// <summary>
    /// Provides document importer dependency registration.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds document import services.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddDocumentsImporter(this IServiceCollection services)
        {
            services.AddBenefitImporter();
            services.AddStatementImporter();
            services.AddPaySlipImporter();

            return services;
        }

        /// <summary>
        /// Adds benefit document import services.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddBenefitImporter(this IServiceCollection services)
        {
            services.AddAutoMapper(_ => { }, typeof(StandardBankPetrolCardMappingProfile).Assembly);

            services.AddScoped<VolkswagenCarFinancePdfReader>();
            services.AddScoped<VolkswagenCarFinancePdfParser>();
            services.AddScoped<ICarFinanceStatementImporter, VolkswagenCarFinancePdfImporter>();

            services.AddScoped<IStandardBankPetrolCardPdfReader, StandardBankPetrolCardPdfReader>();
            services.AddScoped<IStandardBankPetrolCardPdfParser, StandardBankPetrolCardPdfParser>();
            services.AddScoped<IBenefitImporter, StandardBankPetrolCardPdfImporter>();
            services.AddScoped<IBenefitImportService>(serviceProvider =>
                new BenefitImportService(serviceProvider.GetRequiredService<IEnumerable<IBenefitImporter>>()));

            return services;
        }

        /// <summary>
        /// Adds statement import services.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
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

        /// <summary>
        /// Adds payslip import services.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection.</returns>
        private static IServiceCollection AddPaySlipImporter(this IServiceCollection services)
        {
            services.AddScoped<ISagePaySlipReader, SagePaySlipReader>();
            services.AddScoped<ISagePaySlipParser, SagePaySlipParser>();
            services.AddScoped<IPaySlipImporter, SagePaySlipImporter>();
            services.AddScoped<IPaySlipImportService>(sp =>
                new PaySlipImportService(sp.GetRequiredService<IEnumerable<IPaySlipImporter>>()));

            return services;
        }
    }
}
