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

        private IBrowserFile? selectedFile;
        private string selectedProviderId = "capitec";
        private string? statusMessage;
        private Severity statusSeverity = Severity.Info;
        private bool isUploading;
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

        private void OnFileSelected(IBrowserFile file)
        {
            selectedFile = file;
            statusMessage = null;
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
                await uploadControl.ClearAsync();
            }
        }

        private async Task UploadAsync()
        {
            if (selectedFile is null)
            {
                statusSeverity = Severity.Error;
                statusMessage = "Choose a document before uploading.";
                return;
            }

            isUploading = true;
            statusSeverity = Severity.Info;
            statusMessage = null;

            try
            {
                var result = await StatementUploadService.UploadAsync(SelectedProvider, selectedFile);

                statusSeverity = result.Success ? Severity.Success : Severity.Error;
                statusMessage = result.Message;

                if (result.Success)
                {
                    await ClearSelectedFileAsync(clearStatus: false);
                }
            }
            catch (Exception ex)
            {
                statusSeverity = Severity.Error;
                statusMessage = ex.Message;
            }
            finally
            {
                isUploading = false;
            }
        }
    }
}
