using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using KMLabs.ZakaInsights.Web.Features.Documents.Models;
using KMLabs.ZakaInsights.Web.Features.Documents.Services;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages
{
    public partial class UploadDocuments
    {
        [Inject]
        private IStatementUploadService StatementUploadService { get; set; } = default!;

        private IReadOnlyList<IBrowserFile> selectedFiles = [];
        private string selectedProviderId = "capitec";
        private string? statusMessage;
        private Severity statusSeverity = Severity.Info;
        private IReadOnlyList<StatementUploadFileResult> fileResults = [];
        private bool isUploading;
        private bool isClearingPicker;
        private bool useAsSavingsAccount;
        private string? savingsAccountName;
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? uploadControl;

        private StatementProviderOption SelectedProvider =>
            StatementUploadService.Providers.First(provider => provider.Id == selectedProviderId);

        private string SelectedFileLabel => selectedFiles.Count switch
        {
            0 => "Choose statements",
            1 => selectedFiles[0].Name,
            _ => $"{selectedFiles.Count} statements selected"
        };

        private string DropZoneHelpText => selectedFiles.Count == 0
            ? "Drag and drop PDF statements here, or click to browse."
            : "Click or drop more PDFs to add them.";

        private string UploadButtonText => isUploading
            ? "Uploading..."
            : selectedFiles.Count <= 1 ? "Upload document" : "Upload documents";

        private bool IsUploadDisabled => isUploading || selectedFiles.Count == 0;

        private async Task OnProviderChanged(string providerId)
        {
            selectedProviderId = providerId;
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
                var result = await StatementUploadService.UploadAsync(
                    SelectedProvider,
                    selectedFiles,
                    useAsSavingsAccount,
                    savingsAccountName);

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
    }
}
