using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;
using KMLabs.ZakaInsights.Web.Features.Documents.Services;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages
{
    public partial class UploadDocuments
    {
        [Inject]
        private IStatementUploadService StatementUploadService { get; set; } = default!;

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        [Inject]
        private IClientFeatureService FeatureService { get; set; } = default!;

        private IReadOnlySet<string> disabledFeatures = new HashSet<string>(StringComparer.Ordinal);
        private IReadOnlyList<IBrowserFile> selectedFiles = [];
        private string selectedStatementProviderId = FinancialProviders.CapitecKey;
        private string selectedTransactionProviderId = FinancialProviders.DiscoveryKey;
        private string selectedPaySlipProviderId = "Sage";
        private string selectedCarFinanceProviderId = "volkswagen-financial-services";
        private string selectedBenefitId = "PetrolCard";
        private string selectedBenefitProviderId = "StandardBank";
        private string? statusMessage;
        private Severity statusSeverity = Severity.Info;
        private IReadOnlyList<StatementUploadFileResult> fileResults = [];
        private bool isUploading;
        private bool isLoadingPasswordStatus = true;
        private bool isPasswordRequired;
        private bool isClearingPicker;
        private UploadMode activeUploadMode = UploadMode.Statements;
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? uploadControl;

        private IReadOnlyList<StatementProviderOption> ActiveProviders =>
            activeUploadMode switch
            {
                UploadMode.Statements => StatementUploadService.Providers,
                UploadMode.Transactions => StatementUploadService.TransactionProviders,
                UploadMode.PaySlips => StatementUploadService.PaySlipProviders,
                UploadMode.CarFinance => StatementUploadService.CarFinanceProviders,
                UploadMode.Benefits => SelectedBenefit.Providers,
                _ => []
            };

        private string SelectedProviderId =>
            activeUploadMode switch
            {
                UploadMode.Statements => selectedStatementProviderId,
                UploadMode.Transactions => selectedTransactionProviderId,
                UploadMode.PaySlips => selectedPaySlipProviderId,
                UploadMode.CarFinance => selectedCarFinanceProviderId,
                UploadMode.Benefits => selectedBenefitProviderId,
                _ => string.Empty
            };

        private BenefitUploadOption SelectedBenefit =>
            StatementUploadService.Benefits.First(benefit => benefit.Id == selectedBenefitId);

        private StatementProviderOption SelectedStatementProvider =>
            StatementUploadService.Providers.First(provider => provider.Id == selectedStatementProviderId);

        private StatementProviderOption SelectedTransactionProvider =>
            StatementUploadService.TransactionProviders.First(provider => provider.Id == selectedTransactionProviderId);

        private StatementProviderOption SelectedPaySlipProvider =>
            StatementUploadService.PaySlipProviders.First(provider => provider.Id == selectedPaySlipProviderId);

        private StatementProviderOption SelectedBenefitProvider =>
            SelectedBenefit.Providers.First(provider => provider.Id == selectedBenefitProviderId);

        private string ProviderLabel => activeUploadMode switch
        {
            UploadMode.Statements => "Bank",
            UploadMode.Transactions => "Bank",
            UploadMode.CarFinance => "Finance provider",
            _ => "Provider"
        };

        private string SelectedFileLabel => selectedFiles.Count switch
        {
            0 => activeUploadMode switch
            {
                UploadMode.Statements => "Choose statements",
                UploadMode.Transactions => "Choose transactions CSV",
                UploadMode.PaySlips => "Choose payslips",
                UploadMode.CarFinance => "Choose car finance statements",
                UploadMode.Benefits => "Choose benefit statements",
                _ => "Choose documents"
            },
            1 => selectedFiles[0].Name,
            _ => activeUploadMode switch
            {
                UploadMode.Statements => $"{selectedFiles.Count} statements selected",
                UploadMode.Transactions => $"{selectedFiles.Count} transaction files selected",
                UploadMode.PaySlips => $"{selectedFiles.Count} payslips selected",
                UploadMode.CarFinance => $"{selectedFiles.Count} car finance statements selected",
                UploadMode.Benefits => $"{selectedFiles.Count} benefit statements selected",
                _ => $"{selectedFiles.Count} documents selected"
            }
        };

        private string DropZoneHelpText => selectedFiles.Count == 0
            ? activeUploadMode switch
            {
                UploadMode.Statements => "Drag and drop PDF statements here, or click to browse.",
                UploadMode.Transactions => "Drag and drop CSV transaction files here, or click to browse.",
                UploadMode.PaySlips => "Drag and drop PDF payslips here, or click to browse.",
                UploadMode.CarFinance => "Drag and drop PDF car finance statements here, or click to browse.",
                UploadMode.Benefits => "Drag and drop PDF benefit statements here, or click to browse.",
                _ => "Drag and drop documents here, or click to browse."
            }
            : activeUploadMode switch
            {
                UploadMode.Statements => "Click or drop more PDFs to add them.",
                UploadMode.Transactions => "Click or drop more CSV files to add them.",
                _ => "Click or drop more PDFs to add them."
            };

        private string UploadButtonText => isUploading
            ? "Uploading..."
            : activeUploadMode switch
            {
                UploadMode.Statements => selectedFiles.Count <= 1 ? "Upload statement" : "Upload statements",
                UploadMode.Transactions => "Upload transactions",
                UploadMode.PaySlips => selectedFiles.Count <= 1 ? "Upload payslip" : "Upload payslips",
                UploadMode.CarFinance => selectedFiles.Count <= 1 ? "Upload car finance statement" : "Upload car finance statements",
                UploadMode.Benefits => selectedFiles.Count <= 1 ? "Upload benefit statement" : "Upload benefit statements",
                _ => "Upload documents"
            };

        private string AcceptedFileTypes => activeUploadMode == UploadMode.Transactions
            ? ".csv,text/csv"
            : ".pdf,application/pdf";

        private string DropZoneAriaLabel => activeUploadMode switch
        {
            UploadMode.Statements => "Choose or drop a statement",
            UploadMode.Transactions => "Choose or drop a transaction CSV",
            UploadMode.PaySlips => "Choose or drop a payslip",
            UploadMode.CarFinance => "Choose or drop a car finance statement",
            UploadMode.Benefits => "Choose or drop a benefit statement",
            _ => "Choose or drop a document"
        };

        private string UploadingText => activeUploadMode switch
        {
            UploadMode.Statements => "Uploading statements...",
            UploadMode.Transactions => "Uploading transactions...",
            UploadMode.PaySlips => "Uploading payslips...",
            UploadMode.CarFinance => "Uploading car finance statements...",
            UploadMode.Benefits => "Uploading benefit statements...",
            _ => "Uploading documents..."
        };

        private bool IsDocumentStorageDisabled => disabledFeatures.Contains(activeUploadMode switch
        {
            UploadMode.Statements => FeatureNames.PersistBankStatementDocuments,
            UploadMode.Transactions => FeatureNames.PersistTransactionImportDocuments,
            UploadMode.PaySlips => FeatureNames.PersistPaySlipDocuments,
            UploadMode.CarFinance => FeatureNames.PersistCarFinanceStatementDocuments,
            UploadMode.Benefits => FeatureNames.PersistBenefitStatementDocuments,
            _ => string.Empty
        });

        private bool IsUploadDisabled =>
            isUploading ||
            isLoadingPasswordStatus ||
            isPasswordRequired ||
            selectedFiles.Count == 0;

        /// <inheritdoc />
        protected override async Task OnInitializedAsync()
        {
            try
            {
                var status = await ZakaInsightsClient.GetAsync<DocumentPasswordStatus>(
                    "api/settings/document-password");
                isPasswordRequired = !status.IsSet;
            }
            catch (Exception ex)
            {
                ShowStatus(ex.Message, Severity.Error);
            }
            finally
            {
                isLoadingPasswordStatus = false;
            }

            disabledFeatures = await FeatureService.GetExplicitlyDisabledFeaturesAsync();
        }

        private void OnPasswordSet()
        {
            isPasswordRequired = false;
        }

        private async Task SetUploadModeAsync(UploadMode mode)
        {
            if (activeUploadMode == mode)
            {
                return;
            }

            activeUploadMode = mode;
            await ClearSelectedFileAsync();
        }

        private async Task OnProviderChanged(string providerId)
        {
            if (activeUploadMode == UploadMode.Statements)
            {
                selectedStatementProviderId = providerId;
            }
            else if (activeUploadMode == UploadMode.Transactions)
            {
                selectedTransactionProviderId = providerId;
            }
            else if (activeUploadMode == UploadMode.PaySlips)
            {
                selectedPaySlipProviderId = providerId;
            }
            else if (activeUploadMode == UploadMode.CarFinance)
            {
                selectedCarFinanceProviderId = providerId;
            }
            else
            {
                selectedBenefitProviderId = providerId;
            }

            await ClearSelectedFileAsync();
        }

        private async Task OnBenefitChanged(string benefitId)
        {
            selectedBenefitId = benefitId;
            selectedBenefitProviderId = SelectedBenefit.Providers[0].Id;
            await ClearSelectedFileAsync();
        }

        private void OnFilesSelected(IReadOnlyList<IBrowserFile>? files)
        {
            if (files is null || files.Count == 0)
            {
                selectedFiles = [];
                return;
            }

            selectedFiles = files;

            if (!isClearingPicker)
            {
                statusMessage = null;
                fileResults = [];
            }
        }

        private Task ClearSelectedFileAsync()
        {
            return ClearSelectedFileAsync(clearStatus: true);
        }

        private async Task ClearSelectedFileAsync(bool clearStatus)
        {
            selectedFiles = [];

            if (clearStatus)
            {
                statusMessage = null;
                fileResults = [];
            }

            if (uploadControl is not null)
            {
                isClearingPicker = true;

                try
                {
                    await uploadControl.ClearAsync();
                }
                catch (Exception ex)
                {
                    if (clearStatus)
                    {
                        ShowStatus($"The file picker could not be cleared. {ex.Message}", Severity.Warning);
                    }
                }
                finally
                {
                    isClearingPicker = false;
                }
            }
        }

        private void DismissStatusMessage()
        {
            statusMessage = null;
        }

        private async Task UploadAsync()
        {
            if (isPasswordRequired)
            {
                ShowStatus("Set a document password before uploading documents.", Severity.Error);
                return;
            }

            if (selectedFiles.Count == 0)
            {
                ShowStatus("Choose at least one document before uploading.", Severity.Error);
                return;
            }

            isUploading = true;
            statusSeverity = Severity.Info;
            statusMessage = null;

            try
            {
                var result = activeUploadMode switch
                {
                    UploadMode.Statements => await StatementUploadService.UploadAsync(
                        SelectedStatementProvider,
                        selectedFiles),
                    UploadMode.Transactions => await StatementUploadService.UploadTransactionsAsync(
                        SelectedTransactionProvider,
                        selectedFiles),
                    UploadMode.PaySlips => await StatementUploadService.UploadPaySlipsAsync(
                        SelectedPaySlipProvider,
                        selectedFiles),
                    UploadMode.CarFinance => await StatementUploadService.UploadCarFinanceAsync(
                        StatementUploadService.CarFinanceProviders.First(provider => provider.Id == selectedCarFinanceProviderId), selectedFiles),
                    UploadMode.Benefits => await StatementUploadService.UploadBenefitsAsync(
                        SelectedBenefitProvider,
                        selectedFiles),
                    _ => throw new InvalidOperationException("The selected upload type is not supported.")
                };

                if (result.Success)
                {
                    await ClearSelectedFileAsync(clearStatus: false);
                }

                fileResults = result.Files;

                if (result.Success)
                {
                    statusMessage = null;
                }
                else
                {
                    ShowStatus(result.Message, Severity.Error);
                }
            }
            catch (Exception ex)
            {
                ShowStatus(ex.Message, Severity.Error);
            }
            finally
            {
                isUploading = false;
            }
        }

        private void ShowStatus(string message, Severity severity)
        {
            statusSeverity = severity;
            statusMessage = message;
        }

        private enum UploadMode
        {
            Statements,
            Transactions,
            PaySlips,
            Benefits,
            CarFinance
        }
    }
}
