using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Features.Documents.Pages;

public partial class Documents
{
    private const string ViewerId = "document-pdf-viewer";
    [Inject] private IZakaInsightsClient Client { get; set; } = default!;
    [Inject] private IClientFeatureService FeatureService { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;
    private IReadOnlySet<string> disabledFeatures = new HashSet<string>(StringComparer.Ordinal);
    private IReadOnlyList<GeneratedDocumentInfo> documents = [];
    private GeneratedDocumentInfo? selectedDocument;
    private byte[]? selectedContent;
    private CancellationTokenSource? generationCancellation;
    private string documentSearch = string.Empty;
    private DocumentKind selectedDocumentKind = DocumentKind.Budget;
    private bool isLoading = true;
    private bool isPasswordRequired;
    private bool isGenerating;
    private bool isEmailDialogOpen;
    private bool emailCurrentBudget;
    private bool isSendingEmail;
    private bool isInteractive;
    private bool interimBudgetReportsEnabled;
    private bool onDemandDocumentEmailsEnabled;
    private string? errorMessage;
    private string? emailErrorMessage;
    private string? emailSuccessMessage;

    private bool IsDocumentStorageDisabled => disabledFeatures.Contains(selectedDocumentKind switch
    {
        DocumentKind.Statement => FeatureNames.PersistBankStatementDocuments,
        DocumentKind.CarFinanceStatement => FeatureNames.PersistCarFinanceStatementDocuments,
        DocumentKind.PaySlip => FeatureNames.PersistPaySlipDocuments,
        DocumentKind.Budget => FeatureNames.PersistBudgetReportDocuments,
        _ => string.Empty
    });

    private string DocumentListHeading => selectedDocumentKind switch
    {
        DocumentKind.Statement => "Statements",
        DocumentKind.CarFinanceStatement => "Car finance statements",
        DocumentKind.PaySlip => "Payslips",
        _ => "Budgets"
    };

    private string GetPreviewTitle(GeneratedDocumentInfo document)
    {
        return document.IsStored
            ? document.FileName
            : $"ZakaInsights_Budget_Report_{document.PeriodEnd:MMMM_yyyy}.pdf";
    }

    private IReadOnlyList<GeneratedDocumentInfo> VisibleDocuments => documents
        .Where(document =>
            document.Kind == selectedDocumentKind &&
            (string.IsNullOrWhiteSpace(documentSearch) ||
             document.Name.Contains(documentSearch.Trim(), StringComparison.OrdinalIgnoreCase) ||
             document.FileName.Contains(documentSearch.Trim(), StringComparison.OrdinalIgnoreCase) ||
             document.Description.Contains(documentSearch.Trim(), StringComparison.OrdinalIgnoreCase)))
        .ToList();

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var status = await Client.GetAsync<DocumentPasswordStatus>("api/settings/document-password");
            isPasswordRequired = !status.IsSet;
            var financialSettings = await Client.GetAsync<FinancialSettings>("api/settings/financial");
            interimBudgetReportsEnabled = financialSettings.InterimBudgetReportsEnabled;
            onDemandDocumentEmailsEnabled = await FeatureService.IsEnabledAsync(
                FeatureNames.OnDemandDocumentEmails);
            if (!isPasswordRequired)
                documents = await Client.GetAsync<IReadOnlyList<GeneratedDocumentInfo>>("api/documents");
        }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally { isLoading = false; }

        disabledFeatures = await FeatureService.GetExplicitlyDisabledFeaturesAsync();
    }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            isInteractive = true;

        return Task.CompletedTask;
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
            selectedContent = await Client.GetBytesAsync(GetDocumentUrl(document), ct);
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

    private async Task DownloadAsync()
    {
        if (selectedDocument == null) return;
        isGenerating = true;
        try
        {
            var content = selectedContent ?? await Client.GetBytesAsync(
                GetDocumentUrl(selectedDocument, download: true));
            var fileName = GetPreviewTitle(selectedDocument);
            await Js.InvokeVoidAsync("zakaDocuments.download", content, selectedDocument.ContentType, fileName);
        }
        catch (Exception ex) { errorMessage = ex.Message; }
        finally { isGenerating = false; }
    }

    private void OpenEmailDialog()
    {
        emailCurrentBudget = false;
        emailErrorMessage = null;
        emailSuccessMessage = null;
        isEmailDialogOpen = true;
    }

    private void OpenCurrentBudgetEmailDialog()
    {
        emailCurrentBudget = true;
        emailErrorMessage = null;
        emailSuccessMessage = null;
        isEmailDialogOpen = true;
    }

    private void CloseEmailDialog()
    {
        if (isSendingEmail)
        {
            return;
        }

        isEmailDialogOpen = false;
        emailErrorMessage = null;
    }

    private async Task ConfirmEmailAsync()
    {
        if (!emailCurrentBudget && selectedDocument == null)
        {
            return;
        }

        isSendingEmail = true;
        emailErrorMessage = null;

        try
        {
            var path = emailCurrentBudget
                ? "api/documents/budget/current/email"
                : $"api/documents/{Uri.EscapeDataString(selectedDocument!.Id)}/email";
            await Client.PostAsync<object, bool>(path, new { });
            isEmailDialogOpen = false;
            emailSuccessMessage = emailCurrentBudget
                ? "Your budget progress report will be sent to your registered email address shortly."
                : "The document will be sent to your registered email address shortly.";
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

    private async Task OnDocumentKindChangedAsync(DocumentKind value)
    {
        selectedDocumentKind = value;
        await SynchronizeSelectionAsync();
    }

    private async Task OnDocumentSearchChangedAsync(ChangeEventArgs args)
    {
        documentSearch = args.Value?.ToString() ?? string.Empty;
        await SynchronizeSelectionAsync();
    }

    private async Task SynchronizeSelectionAsync()
    {
        var firstDocument = VisibleDocuments.FirstOrDefault();
        if (firstDocument == null)
        {
            await ClearSelectionAsync();
            return;
        }

        if (selectedDocument is { } selected &&
            selected.Id == firstDocument.Id &&
            selected.IsStored == firstDocument.IsStored)
            return;

        await ViewAsync(firstDocument);
    }

    private async Task ClearSelectionAsync()
    {
        await CancelGenerationAsync();
        selectedDocument = null;
        selectedContent = null;
        isGenerating = false;
        try { await Js.InvokeVoidAsync("zakaDocuments.release", ViewerId); }
        catch (JSDisconnectedException) { }
    }

    private string GetDocumentUrl(GeneratedDocumentInfo document, bool download = false)
    {
        var escapedId = Uri.EscapeDataString(document.Id);
        return document.IsStored
            ? $"api/documents/stored/{escapedId}?download={download.ToString().ToLowerInvariant()}"
            : $"api/documents/{escapedId}?download={download.ToString().ToLowerInvariant()}";
    }

    private static string GetDocumentIcon(DocumentKind kind) => kind switch
    {
        DocumentKind.PaySlip => Icons.Material.Rounded.ReceiptLong,
        DocumentKind.Statement => Icons.Material.Rounded.AccountBalance,
        DocumentKind.CarFinanceStatement => Icons.Material.Rounded.DirectionsCar,
        _ => Icons.Material.Rounded.PictureAsPdf
    };

    private static string GetDocumentKindClass(DocumentKind kind) =>
        $"document-icon-{kind.ToString().ToLowerInvariant()}";

    private static string GetDocumentDateLabel(GeneratedDocumentInfo document)
    {
        if (document.Kind == DocumentKind.Budget)
        {
            return $"{document.PeriodStart:dd MMM yyyy} - {document.PeriodEnd:dd MMM yyyy}";
        }

        if (document.Kind == DocumentKind.PaySlip)
        {
            var separator = document.Description.LastIndexOf(" \u00B7 ", StringComparison.Ordinal);
            if (separator >= 0)
            {
                return document.Description[..separator];
            }
        }

        return document.Description;
    }

    private string GetDocumentClass(GeneratedDocumentInfo document) =>
        selectedDocument is { } selected &&
        document.Id == selected.Id &&
        document.IsStored == selected.IsStored
            ? "document-list-item selected"
            : "document-list-item";
    private Task CancelGenerationAsync()
    {
        generationCancellation?.Cancel();
        generationCancellation?.Dispose();
        generationCancellation = null;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await CancelGenerationAsync();
        if (!isInteractive)
            return;

        try { await Js.InvokeVoidAsync("zakaDocuments.release", ViewerId); }
        catch (JSDisconnectedException) { }
    }
}
