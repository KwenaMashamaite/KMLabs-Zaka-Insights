using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;
using KMLabs.ZakaInsights.Web.Features.Documents.Services;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages
{
    public partial class UploadDocuments
    {
        [Inject]
        private IStatementUploadService StatementUploadService { get; set; } = default!;

        private IReadOnlyList<IBrowserFile> selectedFiles = [];
        private string selectedStatementProviderId = FinancialProviders.CapitecKey;
        private string selectedTransactionProviderId = FinancialProviders.DiscoveryKey;
        private string? statusMessage;
        private Severity statusSeverity = Severity.Info;
        private IReadOnlyList<StatementUploadFileResult> fileResults = [];
        private bool isUploading;
        private bool isClearingPicker;
        private bool useAsSavingsAccount;
        private string? savingsAccountName;
        private UploadMode activeUploadMode = UploadMode.Statements;
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? uploadControl;

        private IReadOnlyList<StatementProviderOption> ActiveProviders =>
            activeUploadMode == UploadMode.Statements
                ? StatementUploadService.Providers
                : StatementUploadService.TransactionProviders;

        private string SelectedProviderId =>
            activeUploadMode == UploadMode.Statements
                ? selectedStatementProviderId
                : selectedTransactionProviderId;

        private StatementProviderOption SelectedStatementProvider =>
            StatementUploadService.Providers.First(provider => provider.Id == selectedStatementProviderId);

        private StatementProviderOption SelectedTransactionProvider =>
            StatementUploadService.TransactionProviders.First(provider => provider.Id == selectedTransactionProviderId);

        private string SelectedFileLabel => selectedFiles.Count switch
        {
            0 => activeUploadMode == UploadMode.Statements ? "Choose statements" : "Choose transactions CSV",
            1 => selectedFiles[0].Name,
            _ => activeUploadMode == UploadMode.Statements
                ? $"{selectedFiles.Count} statements selected"
                : $"{selectedFiles.Count} transaction files selected"
        };

        private string DropZoneHelpText => selectedFiles.Count == 0
            ? activeUploadMode == UploadMode.Statements
                ? "Drag and drop PDF statements here, or click to browse."
                : "Drag and drop CSV transaction files here, or click to browse."
            : activeUploadMode == UploadMode.Statements
                ? "Click or drop more PDFs to add them."
                : "Click or drop more CSV files to add them.";

        private string UploadButtonText => isUploading
            ? "Uploading..."
            : activeUploadMode == UploadMode.Statements
                ? selectedFiles.Count <= 1 ? "Upload statement" : "Upload statements"
                : "Upload transactions";

        private string AcceptedFileTypes => activeUploadMode == UploadMode.Statements
            ? ".pdf,application/pdf"
            : ".csv,text/csv";

        private string DropZoneAriaLabel => activeUploadMode == UploadMode.Statements
            ? "Choose or drop a statement"
            : "Choose or drop a transaction CSV";

        private string UploadingText => activeUploadMode == UploadMode.Statements
            ? "Uploading statements..."
            : "Uploading transactions...";

        private bool IsUploadDisabled => isUploading || selectedFiles.Count == 0;

        private async Task SetUploadModeAsync(UploadMode mode)
        {
            if (activeUploadMode == mode)
            {
                return;
            }

            activeUploadMode = mode;
            ResetSavingsSelection();
            await ClearSelectedFileAsync();
        }

        private async Task OnProviderChanged(string providerId)
        {
            if (activeUploadMode == UploadMode.Statements)
            {
                selectedStatementProviderId = providerId;
            }
            else
            {
                selectedTransactionProviderId = providerId;
            }

            ResetSavingsSelection();
            await ClearSelectedFileAsync();
        }

        private Task OnSavingsAccountChanged(bool value)
        {
            useAsSavingsAccount = value;

            if (!useAsSavingsAccount)
            {
                savingsAccountName = null;
            }

            return Task.CompletedTask;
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
                var result = activeUploadMode == UploadMode.Statements
                    ? await StatementUploadService.UploadAsync(
                        SelectedStatementProvider,
                        selectedFiles,
                        useAsSavingsAccount,
                        savingsAccountName)
                    : await StatementUploadService.UploadTransactionsAsync(
                        SelectedTransactionProvider,
                        selectedFiles);

                if (result.Success)
                {
                    ResetSavingsSelection();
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

        private void ResetSavingsSelection()
        {
            useAsSavingsAccount = false;
            savingsAccountName = null;
        }

        private enum UploadMode
        {
            Statements,
            Transactions
        }
    }
}
