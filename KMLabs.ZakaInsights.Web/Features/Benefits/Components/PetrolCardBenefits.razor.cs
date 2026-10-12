using System.Globalization;
using ApexCharts;
using KMLabs.ZakaInsights.DTOs.Benefits;
using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Features.Benefits.Components;

/// <summary>
/// Displays imported petrol-card statements and manages the recurring company limit.
/// </summary>
public partial class PetrolCardBenefits
{
    private const string DocumentViewerId = "petrol-card-statement-viewer";
    private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
    private readonly ApexChartOptions<PetrolCardStatement> fuelUsageChartOptions = CreateChartOptions("Litres", " L");
    private readonly ApexChartOptions<PetrolCardStatement> distanceChartOptions = CreateChartOptions("Kilometres", " km");

    [Inject]
    private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    private IReadOnlyList<PetrolCardBenefit> petrolCards = [];
    private string? selectedProvider;
    private int? selectedCardId;
    private int? selectedStatementId;
    private string statementSearch = string.Empty;
    private string? statusMessage;
    private string? actionErrorMessage;
    private string documentDialogTitle = "Statement";
    private Severity statusSeverity = Severity.Info;
    private BenefitsTab activeTab = BenefitsTab.Transactions;
    private PetrolCardUsageView usageView = PetrolCardUsageView.Fuel;
    private PetrolCardTransactionSort transactionSort = PetrolCardTransactionSort.Date;
    private bool transactionSortDescending = true;
    private bool isLoading = true;
    private bool isLimitDialogOpen;
    private bool isSavingLimit;
    private bool isDocumentDialogOpen;
    private bool isLoadingDocument;
    private decimal? editedCompanyLimit;
    private PetrolCardStatement? documentStatement;

    private PetrolCardBenefit? SelectedCard => petrolCards.FirstOrDefault(card =>
        card.Id == selectedCardId &&
        string.Equals(card.Provider, selectedProvider, StringComparison.OrdinalIgnoreCase));

    private PetrolCardStatement? SelectedStatement => SelectedCard?.Statements
        .FirstOrDefault(statement => statement.Id == selectedStatementId);

    private IReadOnlyList<(PetrolCardBenefit Card, PetrolCardStatement Statement)> AllStatementOptions => petrolCards
        .SelectMany(card => card.Statements.Select(statement => (Card: card, Statement: statement)))
        .OrderByDescending(option => option.Statement.StatementMonth)
        .ThenBy(option => option.Card.Provider)
        .ThenBy(option => option.Statement.Id)
        .ToList();

    private IReadOnlyList<(PetrolCardBenefit Card, PetrolCardStatement Statement)> VisibleStatementOptions =>
        string.IsNullOrWhiteSpace(statementSearch)
        ? AllStatementOptions
        : AllStatementOptions
            .Where(option =>
                option.Statement.StatementMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
                    .Contains(statementSearch, StringComparison.OrdinalIgnoreCase) ||
                option.Statement.StatementMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)
                    .Contains(statementSearch, StringComparison.OrdinalIgnoreCase))
            .ToList();

    private IReadOnlyList<PetrolCardStatement> AllStatements => AllStatementOptions
        .Select(option => option.Statement)
        .ToList();

    private IReadOnlyList<PetrolCardStatement> UsageStatements => AllStatements
        .OrderBy(statement => statement.StatementMonth)
        .ToList();

    private string FuelUsageGraphKey => $"fuel:{GetUsageGraphKey()}";

    private string DistanceGraphKey => $"distance:{GetUsageGraphKey()}";

    private string UsageChartMinWidth => $"{Math.Max(620, UsageStatements.Count * 90)}px";

    private IReadOnlyList<PetrolCardTransaction> SortedTransactions => SortTransactions(
        SelectedStatement?.Transactions ?? []);

    private decimal SalaryContribution => SelectedStatement is { } statement && SelectedCard is { } card
        ? Math.Max(statement.TotalAmount - card.CompanyLimit, 0m)
        : 0m;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync(
        string? preferredProvider = null,
        int? preferredCardId = null,
        int? preferredStatementId = null)
    {
        isLoading = true;
        statusMessage = null;

        try
        {
            petrolCards = await ZakaInsightsClient.GetAsync<IReadOnlyList<PetrolCardBenefit>>(
                "api/benefits/petrol-card");
            var preferredOption = AllStatementOptions.FirstOrDefault(option =>
                preferredCardId.HasValue &&
                preferredStatementId.HasValue &&
                option.Card.Id == preferredCardId.Value &&
                option.Statement.Id == preferredStatementId.Value &&
                string.Equals(option.Card.Provider, preferredProvider, StringComparison.OrdinalIgnoreCase));
            var selectedOption = preferredOption.Card is not null
                ? preferredOption
                : AllStatementOptions.FirstOrDefault();
            SelectStatement(selectedOption.Card, selectedOption.Statement);
        }
        catch (Exception ex)
        {
            statusSeverity = Severity.Error;
            statusMessage = ex.Message;
        }
        finally
        {
            isLoading = false;
        }
    }

    private void OnStatementSearchChanged(ChangeEventArgs args)
    {
        statementSearch = args.Value?.ToString() ?? string.Empty;
        if (selectedStatementId.HasValue && VisibleStatementOptions.All(option => !IsSelectedStatement(option.Card, option.Statement)))
        {
            var firstVisible = VisibleStatementOptions.FirstOrDefault();
            SelectStatement(firstVisible.Card, firstVisible.Statement);
        }
    }

    private void SelectStatement(PetrolCardBenefit? card, PetrolCardStatement? statement)
    {
        selectedProvider = card?.Provider;
        selectedCardId = card?.Id;
        selectedStatementId = statement?.Id;
    }

    private bool IsSelectedStatement(PetrolCardBenefit card, PetrolCardStatement statement)
    {
        return card.Id == selectedCardId &&
            statement.Id == selectedStatementId &&
            string.Equals(card.Provider, selectedProvider, StringComparison.OrdinalIgnoreCase);
    }

    private void SetTab(BenefitsTab tab)
    {
        activeTab = tab;
    }

    private string GetTabClass(BenefitsTab tab)
    {
        return activeTab == tab ? "active-view-button" : string.Empty;
    }

    private void SetUsageView(PetrolCardUsageView view)
    {
        usageView = view;
    }

    private string GetUsageViewButtonClass(PetrolCardUsageView view)
    {
        return usageView == view ? "active-view-button" : string.Empty;
    }

    private bool IsTransactionSortActive(PetrolCardTransactionSort sort)
    {
        return transactionSort == sort;
    }

    private string TransactionSortIcon => transactionSortDescending
        ? Icons.Material.Rounded.ArrowDownward
        : Icons.Material.Rounded.ArrowUpward;

    private void ToggleTransactionSort(PetrolCardTransactionSort sort)
    {
        if (transactionSort == sort)
        {
            transactionSortDescending = !transactionSortDescending;
            return;
        }

        transactionSort = sort;
        transactionSortDescending = true;
    }

    private void OpenLimitDialog()
    {
        if (SelectedCard is null)
        {
            return;
        }

        editedCompanyLimit = SelectedCard.CompanyLimit;
        actionErrorMessage = null;
        isLimitDialogOpen = true;
    }

    private void CloseLimitDialog()
    {
        if (isSavingLimit)
        {
            return;
        }

        isLimitDialogOpen = false;
        actionErrorMessage = null;
    }

    private async Task SaveLimitAsync()
    {
        if (SelectedCard is null || editedCompanyLimit is null || editedCompanyLimit < 0m)
        {
            return;
        }

        isSavingLimit = true;
        actionErrorMessage = null;
        var provider = SelectedCard.Provider;
        var cardId = SelectedCard.Id;
        var statementId = selectedStatementId;

        try
        {
            await ZakaInsightsClient.PutAsync<UpdatePetrolCardLimitRequest, PetrolCardLimit>(
                $"api/benefits/petrol-card/{Uri.EscapeDataString(provider)}/{cardId}/limit",
                new UpdatePetrolCardLimitRequest(editedCompanyLimit.Value));
            isLimitDialogOpen = false;
            await LoadAsync(provider, cardId, statementId);
            statusSeverity = Severity.Success;
            statusMessage = "Company limit updated successfully.";
        }
        catch (Exception ex)
        {
            actionErrorMessage = ex.Message;
        }
        finally
        {
            isSavingLimit = false;
        }
    }

    private async Task ViewStatementDocumentAsync(PetrolCardStatement statement)
    {
        if (statement.DocumentId is not { } documentId)
        {
            return;
        }

        documentStatement = statement;
        documentDialogTitle = statement.StatementMonth.ToString("MMMM yyyy");
        isDocumentDialogOpen = true;
        isLoadingDocument = true;
        actionErrorMessage = null;

        try
        {
            var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}");
            await Js.InvokeVoidAsync("zakaDocuments.show", DocumentViewerId, content, "application/pdf");
        }
        catch (Exception ex)
        {
            actionErrorMessage = ex.Message;
        }
        finally
        {
            isLoadingDocument = false;
        }
    }

    private async Task DownloadStatementDocumentAsync()
    {
        if (documentStatement?.DocumentId is not { } documentId)
        {
            return;
        }

        try
        {
            var content = await ZakaInsightsClient.GetBytesAsync($"api/documents/stored/{documentId}?download=true");
            var fileName = $"Petrol_Card_{documentStatement.StatementMonth:MMMM_yyyy}.pdf";
            await Js.InvokeVoidAsync("zakaDocuments.download", content, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            actionErrorMessage = ex.Message;
        }
    }

    private async Task CloseDocumentDialogAsync()
    {
        isDocumentDialogOpen = false;
        documentStatement = null;
        actionErrorMessage = null;

        try
        {
            await Js.InvokeVoidAsync("zakaDocuments.release", DocumentViewerId);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private static ApexChartOptions<PetrolCardStatement> CreateChartOptions(string axisTitle, string unit)
    {
        return new ApexChartOptions<PetrolCardStatement>
        {
            Chart = new Chart
            {
                Toolbar = new Toolbar { Show = false }
            },
            Xaxis = new XAxis
            {
                Title = new AxisTitle { Text = "Period" }
            },
            Stroke = new Stroke { Curve = Curve.Smooth, Width = 3 },
            Markers = new Markers { Size = 4 },
            Yaxis =
            [
                new YAxis
                {
                    Title = new AxisTitle { Text = axisTitle },
                    Labels = new YAxisLabels
                    {
                        Formatter = $"function(value) {{ return value.toLocaleString() + '{unit}'; }}"
                    }
                }
            ]
        };
    }

    private static string FormatCurrency(decimal value)
    {
        return string.Format(CurrencyCulture, "R{0:N2}", value);
    }

    private static string GetStatementMonthLabel(PetrolCardStatement statement)
    {
        return statement.StatementMonth.ToString("MMM yyyy");
    }

    private string GetUsageGraphKey()
    {
        return string.Join(
            ':',
            AllStatementOptions.Select(option =>
                $"{option.Card.Provider}-{option.Card.Id}-{option.Statement.Id}"));
    }

    private static string FormatFuelLocation(PetrolCardTransaction transaction)
    {
        var merchant = !string.IsNullOrWhiteSpace(transaction.Merchant)
            ? transaction.Merchant
            : transaction.OilCompany;
        var values = new[] { merchant, transaction.Town }
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return values.Count == 0 ? string.Empty : string.Join(" · ", values);
    }

    private IReadOnlyList<PetrolCardTransaction> SortTransactions(
        IReadOnlyList<PetrolCardTransaction> transactions)
    {
        return transactionSort switch
        {
            PetrolCardTransactionSort.Date => transactionSortDescending
                ? transactions.OrderByDescending(transaction => transaction.TransactionDate)
                    .ThenByDescending(transaction => transaction.TransactionTime)
                    .ToList()
                : transactions.OrderBy(transaction => transaction.TransactionDate)
                    .ThenBy(transaction => transaction.TransactionTime)
                    .ToList(),
            PetrolCardTransactionSort.Odometer => SortNullableTransactions(
                transactions,
                transaction => transaction.Odometer),
            PetrolCardTransactionSort.Litres => SortNullableTransactions(
                transactions,
                transaction => transaction.Litres),
            PetrolCardTransactionSort.Amount => transactionSortDescending
                ? transactions.OrderByDescending(transaction => transaction.TotalAmount).ToList()
                : transactions.OrderBy(transaction => transaction.TotalAmount).ToList(),
            _ => transactions
        };
    }

    private IReadOnlyList<PetrolCardTransaction> SortNullableTransactions<TValue>(
        IReadOnlyList<PetrolCardTransaction> transactions,
        Func<PetrolCardTransaction, TValue?> selector)
        where TValue : struct, IComparable<TValue>
    {
        var populated = transactions.Where(transaction => selector(transaction).HasValue);
        var sorted = transactionSortDescending
            ? populated.OrderByDescending(transaction => selector(transaction)!.Value)
            : populated.OrderBy(transaction => selector(transaction)!.Value);

        return sorted
            .Concat(transactions.Where(transaction => !selector(transaction).HasValue))
            .ToList();
    }

    private static string FormatOdometer(int? value)
    {
        return value.HasValue ? value.Value.ToString("N0") : string.Empty;
    }

    private static string FormatOptionalLitres(decimal? value)
    {
        return value.HasValue ? value.Value.ToString("N2") : string.Empty;
    }

    private static string FormatLitres(decimal value)
    {
        return $"{value:N2} L";
    }

    private static string FormatWholeKilometres(int value)
    {
        return $"{value:N0} km";
    }

    private static string FormatUploadedAt(DateTime value)
    {
        return value.ToLocalTime().ToString("dd MMM yyyy, HH:mm");
    }

    private enum BenefitsTab
    {
        Transactions,
        VehicleDetails,
        Statements,
        Usage
    }

    private enum PetrolCardUsageView
    {
        Fuel,
        Distance
    }

    private enum PetrolCardTransactionSort
    {
        Date,
        Odometer,
        Litres,
        Amount
    }
}
