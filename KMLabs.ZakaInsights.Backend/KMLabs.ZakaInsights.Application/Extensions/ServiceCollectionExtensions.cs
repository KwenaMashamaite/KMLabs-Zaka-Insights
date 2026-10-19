using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.Application.Utilities;
using KMLabs.ZakaInsights.DocumentsImporter.Extensions;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.Notifications.Extensions;
using KMLabs.Notifications.Services;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.DataProtection;

namespace KMLabs.ZakaInsights.Application.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            foreach (var featureName in FeatureNames.All)
            {
                configuration.GetRequiredFeatureState(featureName);
            }

            services.AddDataAccess(configuration);
            services.AddDocumentsImporter();
            var dataProtectionKeyPath = Path.GetFullPath(
                configuration["DataProtection:KeyPath"] ?? "data-protection-keys");
            services
                .AddDataProtection()
                .SetApplicationName("KMLabs.ZakaInsights")
                .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyPath));

            // Options
            services.Configure<AuthenticationOptions>(
                configuration.GetSection(AuthenticationOptions.SectionName));

            services.Configure<GoogleAuthenticationOptions>(
                configuration.GetSection(GoogleAuthenticationOptions.SectionName));

            services.Configure<DocumentStorageOptions>(
                configuration.GetSection(DocumentStorageOptions.SectionName));

            services
                .AddOptions<BudgetFinalizationQueueOptions>()
                .Bind(configuration.GetSection(BudgetFinalizationQueueOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName),
                    "BudgetFinalizationQueue:QueueName is required.")
                .Validate(options => options.MaxRetries >= 0,
                    "BudgetFinalizationQueue:MaxRetries must be zero or greater.")
                .Validate(options => options.RetryDelaySeconds > 0,
                    "BudgetFinalizationQueue:RetryDelaySeconds must be greater than zero.")
                .ValidateOnStart();

            services.AddNotifications(configuration);
            if (!configuration.GetRequiredFeatureState(FeatureNames.EmailQueueProcessing))
            {
                RemoveHostedService<QueuedEmailDeliveryHostedService>(services);
            }

            // Application services
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IPersonalAccessTokenService, PersonalAccessTokenService>();
            services.AddScoped<IAuthNotificationService, AuthNotificationService>();
            services.AddScoped<IDataDeletionService, DataDeletionService>();
            services.AddScoped<IIntegrationEventPublisher, IntegrationEventPublisher>();
            services.AddScoped<IVerificationCodeService, VerificationCodeService>();
            services.AddScoped<IDiscoveryBankService, DiscoveryBankService>();
            services.AddScoped<ICapitecBankService, CapitecBankService>();
            services.AddScoped<ISavingsService, SavingsService>();
            services.AddScoped<LoanService>();
            services.AddScoped<ILoanService>(
                provider => provider.GetRequiredService<LoanService>());
            services.AddScoped<IIntegrationEventHandler<CreditCardStatementImportedEvent>>(
                provider => provider.GetRequiredService<LoanService>());
            services.AddScoped<IIntegrationEventHandler<CreditCardTransactionsImportedEvent>>(
                provider => provider.GetRequiredService<LoanService>());
            services.AddScoped<ISalaryService, SalaryService>();
            services.AddScoped<IPetrolCardProviderAdapter, StandardBankPetrolCardProviderAdapter>();
            services.AddScoped<IBenefitsService, BenefitsService>();
            services.AddSingleton<IStoredDocumentProtector, StoredDocumentProtector>();
            services.AddSingleton<IStoredDocumentPasswordProtector, StoredDocumentPasswordProtector>();
            services.AddScoped<IStoredDocumentPasswordRotationService, StoredDocumentPasswordRotationService>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IDocumentRetentionService, DocumentRetentionService>();
            services.AddScoped<IBudgetService, BudgetService>();
            services.AddScoped<IReportsService, ReportsService>();
            services.AddScoped<IDocumentGenerationService, DocumentGenerationService>();
            services.AddScoped<IBudgetDocumentDeliveryService, BudgetDocumentDeliveryService>();
            services.AddScoped<IBudgetDocumentDeliverySettingsService, BudgetDocumentDeliverySettingsService>();
            services.AddScoped<IBudgetDocumentEmailSender, BudgetDocumentEmailSender>();
            services.AddScoped<IBudgetFinalizationNotificationService, BudgetFinalizationNotificationService>();
            if (configuration.GetRequiredFeatureState(FeatureNames.BudgetBackgroundQueueProcessing))
            {
                services.AddHostedService<BudgetFinalizationWorker>();
            }
            services.AddScoped<IPaySlipUploadReminderSettingsService, PaySlipUploadReminderSettingsService>();
            services.AddScoped<IPaySlipUploadReminderService, PaySlipUploadReminderService>();
            services.AddScoped<IBudgetPeriodAutomationService, BudgetService>();
            services.AddScoped<IBudgetPeriodNotificationService, BudgetPeriodNotificationService>();
            services.AddScoped<ITransactionCategorizationService, TransactionCategorizationService>();
            services.AddScoped<ICustomTransactionCategoryService, CustomTransactionCategoryService>();
            services.AddScoped<IUserSettingsService, UserSettingsService>();
            services.AddScoped<ITransferRuleService, TransferRuleService>();
            services.AddAutoMapper(_ => { }, typeof(FinancialMappingProfile).Assembly);
            services.AddScoped<IFinancialProviderAdapter, CapitecFinancialProviderAdapter>();
            services.AddScoped<IFinancialProviderAdapter, DiscoveryFinancialProviderAdapter>();
            services.AddScoped<IFinancialDataService, FinancialDataService>();

            // Html templates
            services.AddScoped<HtmlRenderer>();
            services.AddScoped<IRazorComponentRenderer, RazorComponentRenderer>();

            return services;
        }

        private static void RemoveHostedService<THostedService>(IServiceCollection services)
            where THostedService : class, IHostedService
        {
            for (var index = services.Count - 1; index >= 0; index--)
            {
                var descriptor = services[index];
                if (descriptor.ServiceType == typeof(IHostedService) &&
                    descriptor.ImplementationType == typeof(THostedService))
                {
                    services.RemoveAt(index);
                }
            }
        }
    }
}
