using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;
using KMLabs.ZakaInsights.Web.Features.Documents.Services;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.Web.Clients;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages
{
    public partial class UploadDocuments
    {
        [Inject]
        private IStatementUploadService StatementUploadService { get; set; } = default!;

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private IReadOnlyList<IBrowserFile> selectedFiles = [];
        private string selectedStatementProviderId = FinancialProviders.CapitecKey;
        private string selectedTransactionProviderId = FinancialProviders.DiscoveryKey;
        private string selectedPaySlipProviderId = "Sage";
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
                _ => StatementUploadService.PaySlipProviders
            };

        private string SelectedProviderId =>
            activeUploadMode switch
            {
                UploadMode.Statements => selectedStatementProviderId,
                UploadMode.Transactions => selectedTransactionProviderId,
                _ => selectedPaySlipProviderId
            };

        private StatementProviderOption SelectedStatementProvider =>
            StatementUploadService.Providers.First(provider => provider.Id == selectedStatementProviderId);

        private StatementProviderOption SelectedTransactionProvider =>
            StatementUploadService.TransactionProviders.First(provider => provider.Id == selectedTransactionProviderId);

        private StatementProviderOption SelectedPaySlipProvider =>
            StatementUploadService.PaySlipProviders.First(provider => provider.Id == selectedPaySlipProviderId);

        private string ProviderLabel => activeUploadMode == UploadMode.PaySlips
            ? "Provider"
            : "Bank";

        private string SelectedFileLabel => selectedFiles.Count switch
        {
            0 => activeUploadMode switch
            {
                UploadMode.Statements => "Choose statements",
                UploadMode.Transactions => "Choose transactions CSV",
                _ => "Choose payslips"
            },
            1 => selectedFiles[0].Name,
            _ => activeUploadMode switch
            {
                UploadMode.Statements => $"{selectedFiles.Count} statements selected",
                UploadMode.Transactions => $"{selectedFiles.Count} transaction files selected",
                _ => $"{selectedFiles.Count} payslips selected"
            }
        };

        private string DropZoneHelpText => selectedFiles.Count == 0
            ? activeUploadMode switch
            {
                UploadMode.Statements => "Drag and drop PDF statements here, or click to browse.",
                UploadMode.Transactions => "Drag and drop CSV transaction files here, or click to browse.",
                _ => "Drag and drop PDF payslips here, or click to browse."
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
                _ => selectedFiles.Count <= 1 ? "Upload payslip" : "Upload payslips"
            };

        private string AcceptedFileTypes => activeUploadMode == UploadMode.Statements
            ? ".pdf,application/pdf"
            : activeUploadMode == UploadMode.Transactions
                ? ".csv,text/csv"
                : ".pdf,application/pdf";

        private string DropZoneAriaLabel => activeUploadMode == UploadMode.Statements
            ? "Choose or drop a statement"
            : activeUploadMode == UploadMode.Transactions
                ? "Choose or drop a transaction CSV"
                : "Choose or drop a payslip";

        private string UploadingText => activeUploadMode == UploadMode.Statements
            ? "Uploading statements..."
            : activeUploadMode == UploadMode.Transactions
                ? "Uploading transactions..."
                : "Uploading payslips...";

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
            else
            {
                selectedPaySlipProviderId = providerId;
            }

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
                    _ => await StatementUploadService.UploadPaySlipsAsync(
                        SelectedPaySlipProvider,
                        selectedFiles)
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
            PaySlips
        }
    }
}
