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

        [Inject]
        private ISnackbar Snackbar { get; set; } = default!;

        private IBrowserFile? selectedFile;
        private string selectedProviderId = "capitec";
        private string? statusMessage;
        private Severity statusSeverity = Severity.Info;
        private bool isUploading;
        private bool isClearingPicker;
        private MudFileUpload<IBrowserFile>? uploadControl;

        private StatementProviderOption SelectedProvider =>
            StatementUploadService.Providers.First(provider => provider.Id == selectedProviderId);

        private string SelectedFileLabel => selectedFile?.Name ?? "Choose a statement";

        private string DropZoneHelpText => selectedFile is null
            ? "Drag and drop one PDF statement here, or click to browse."
            : "Click or drop another PDF to replace it.";

        private string UploadButtonText => isUploading ? "Uploading..." : "Upload document";

        private bool IsUploadDisabled => isUploading || selectedFile is null;

        private async Task OnProviderChanged(string providerId)
        {
            selectedProviderId = providerId;
            await ClearSelectedFileAsync();
        }

        private void OnFileSelected(IBrowserFile? file)
        {
            if (file is null)
            {
                selectedFile = null;
                return;
            }

            selectedFile = file;

            if (!isClearingPicker)
            {
                statusMessage = null;
            }
        }

        private Task ClearSelectedFileAsync()
        {
            return ClearSelectedFileAsync(clearStatus: true);
        }

        private async Task ClearSelectedFileAsync(bool clearStatus)
        {
            selectedFile = null;

            if (clearStatus)
            {
                statusMessage = null;
            }

            if (uploadControl is not null)
            {
                isClearingPicker = true;

                try
                {
                    await uploadControl.ClearAsync();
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
            if (selectedFile is null)
            {
                ShowStatus("Choose a document before uploading.", Severity.Error);
                return;
            }

            isUploading = true;
            statusSeverity = Severity.Info;
            statusMessage = null;

            try
            {
                var result = await StatementUploadService.UploadAsync(SelectedProvider, selectedFile);

                if (result.Success)
                {
                    await ClearSelectedFileAsync(clearStatus: false);
                }

                ShowStatus(result.Message, result.Success ? Severity.Success : Severity.Error);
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

            Snackbar.Add(
                message,
                severity,
                options =>
                {
                    options.RequireInteraction = true;
                    options.ShowCloseIcon = true;
                });
        }
    }
}
