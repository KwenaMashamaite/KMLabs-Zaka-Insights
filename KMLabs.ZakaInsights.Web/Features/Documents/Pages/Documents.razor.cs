using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages;

public partial class Documents
{
    private const string ViewerId = "document-pdf-viewer";
    [Inject] private IZakaInsightsClient Client { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;
    [Inject] private IClientFeatureService ClientFeatureService { get; set; } = default!;
    private IReadOnlyList<GeneratedDocumentInfo> documents = [];
    private GeneratedDocumentInfo? selectedDocument;
    private byte[]? selectedContent;
    private CancellationTokenSource? generationCancellation;
    private string documentSearch = string.Empty;
    private bool isLoading = true;
    private bool isPasswordRequired;
    private bool isGenerating;
    private bool isEmailDialogOpen;
    private bool isSendingEmail;
    private bool isAdvancedReportsEnabled;
    private BudgetReportType reportType = BudgetReportType.Standard;
    private BudgetDocumentDeliveryReportSelection emailReportSelection =
        BudgetDocumentDeliveryReportSelection.Standard;
    private string? errorMessage;
    private string? emailErrorMessage;
    private string? emailSuccessMessage;

    private string ReportTypeDescription => reportType == BudgetReportType.Standard
        ? "A clear breakdown of your budget performance, spending and transactions."
        : "A deeper review with tailored insights, interpretations and recommendations.";

    private string EmailReportDescription => emailReportSelection switch
    {
        BudgetDocumentDeliveryReportSelection.Advanced =>
            "The Advanced report includes tailored insights, interpretations and recommendations.",
        BudgetDocumentDeliveryReportSelection.Both =>
            "Both the calculation-based Standard report and the insight-rich Advanced report will be attached.",
        _ => "The Standard report provides a calculation-based breakdown without AI-generated analysis."
    };

    private string EmailReportLabel => emailReportSelection == BudgetDocumentDeliveryReportSelection.Both
        ? "Standard and Advanced versions"
        : $"{emailReportSelection} version";

    private IReadOnlyList<GeneratedDocumentInfo> VisibleDocuments => string.IsNullOrWhiteSpace(documentSearch)
        ? documents
        : documents
            .Where(document => document.Name.Contains(documentSearch.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();

    protected override async Task OnInitializedAsync()
    {
        try
        {
            isAdvancedReportsEnabled = await ClientFeatureService.IsEnabledAsync(
                FeatureNames.AdvancedBudgetReports);
            var status = await Client.GetAsync<DocumentPasswordStatus>("api/settings/document-password");
            isPasswordRequired = !status.IsSet;
            if (!isPasswordRequired)
                documents = await Client.GetAsync<IReadOnlyList<GeneratedDocumentInfo>>("api/documents");
        }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally { isLoading = false; }
    }

    private async Task OnPasswordSetAsync()
    {
        isPasswordRequired = false;
        isLoading = true;
        try { documents = await Client.GetAsync<IReadOnlyList<GeneratedDocumentInfo>>("api/documents"); }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally { isLoading = false; }
    }

    private async Task ViewAsync(GeneratedDocumentInfo document)
    {
        await CancelGenerationAsync();
        generationCancellation = new CancellationTokenSource();
        var ct = generationCancellation.Token;
        selectedDocument = document; selectedContent = null; errorMessage = null; isGenerating = true;
        try
        {
            selectedContent = await Client.GetBytesAsync($"api/documents/{Uri.EscapeDataString(document.Id)}?reportType={reportType}", ct);
            ct.ThrowIfCancellationRequested();
            await Js.InvokeVoidAsync("zakaDocuments.show", ViewerId, selectedContent, document.ContentType);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally
        {
            if (selectedDocument?.Id == document.Id)
                isGenerating = false;
        }
    }

    private async Task SetReportTypeAsync(BudgetReportType value)
    {
        if (reportType == value) return;
        reportType = value;
        if (selectedDocument != null) await ViewAsync(selectedDocument);
    }

    private async Task DownloadAsync()
    {
        if (selectedDocument == null) return;
        isGenerating = true;
        try
        {
            var content = selectedContent ?? await Client.GetBytesAsync($"api/documents/{Uri.EscapeDataString(selectedDocument.Id)}?download=true&reportType={reportType}");
            var fileName = $"ZakaInsights_Budget_Insight_{reportType}_{selectedDocument.PeriodEnd:MMMM_yyyy}.pdf";
            await Js.InvokeVoidAsync("zakaDocuments.download", content, selectedDocument.ContentType, fileName);
        }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally { isGenerating = false; }
    }

    private void OpenEmailDialog()
    {
        emailErrorMessage = null;
        emailSuccessMessage = null;
        emailReportSelection = reportType == BudgetReportType.Advanced
            ? BudgetDocumentDeliveryReportSelection.Advanced
            : BudgetDocumentDeliveryReportSelection.Standard;
        isEmailDialogOpen = true;
    }

    private void CloseEmailDialog()
    {
        if (isSendingEmail)
            return;

        isEmailDialogOpen = false;
        emailErrorMessage = null;
    }

    private async Task ConfirmEmailAsync()
    {
        if (selectedDocument == null)
            return;

        isSendingEmail = true;
        emailErrorMessage = null;

        try
        {
            await Client.PostAsync<object, bool>(
                $"api/documents/{Uri.EscapeDataString(selectedDocument.Id)}/email?reportSelection={emailReportSelection}",
                new { });
            isEmailDialogOpen = false;
            emailSuccessMessage = emailReportSelection == BudgetDocumentDeliveryReportSelection.Both
                ? "Both documents were sent to your registered email address."
                : "The document was sent to your registered email address.";
        }
        catch (Exception ex)
        {
            emailErrorMessage = ex.Message;
        }
        finally
        {
            isSendingEmail = false;
        }
    }

    private string GetDocumentClass(GeneratedDocumentInfo document) => document.Id == selectedDocument?.Id ? "document-list-item selected" : "document-list-item";
    private Task CancelGenerationAsync()
    {
        generationCancellation?.Cancel();
        generationCancellation?.Dispose();
        generationCancellation = null;
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await CancelGenerationAsync();
        try { await Js.InvokeVoidAsync("zakaDocuments.release", ViewerId); }
        catch (JSDisconnectedException) { }
    }
}
