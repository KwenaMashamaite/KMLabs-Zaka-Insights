using System.Globalization;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Benefits;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Salary;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>
/// Generates customer documents from the signed-in user's financial data.
/// </summary>
public sealed class DocumentGenerationService : IDocumentGenerationService
{
    private const string ContentType = "application/pdf";
    private const string BudgetsFolder = "Budgets";
    private const int BudgetDocumentStorageVersion = 22;
    private const string IncomeSystemBudgetName = "Other Income";
    private const string UnallocatedSystemBudgetName = "Unallocated transactions";
    private const string LegacyUnallocatedSystemBudgetName = "Unallocated spend";
    private const string Purple = "#5034BE";
    private const string PurpleAccent = "#6D47FF";
    private const string PurpleLight = "#EEE9FF";
    private const string Ink = "#171717";
    private const string Muted = "#6B6B76";
    private const string Soft = "#F6F6F9";
    private const string Border = "#D8D8E2";
    private const string Red = "#E53935";
    private const string RedLight = "#FFF0F0";
    private const string Green = "#009E5C";
    private const string GreenLight = "#EAF8F1";
    private const string Blue = "#247DB3";
    private const string Orange = "#FF7F0E";
    private const string ZakaInsightsIconResourceName =
        "KMLabs.ZakaInsights.Application.Assets.ZakaInsightsIcon.png";
    private const string KMLabsBrandIconResourceName =
        "KMLabs.ZakaInsights.Application.Assets.KMLabsBrandIcon.png";

    private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
    private static readonly string[] SavingsChartPalette =
    [
        PurpleAccent, Green, "#0787D1", "#F2A400", Orange, "#8C949E",
        "#00A6A6", "#CC4F74", "#7357C7", "#5B7C31", "#B86523", "#35618C"
    ];
    private static readonly byte[] ZakaInsightsIcon = LoadEmbeddedResource(ZakaInsightsIconResourceName);
    private static readonly byte[] KMLabsBrandIcon = LoadEmbeddedResource(KMLabsBrandIconResourceName);
    private readonly IBudgetService _budgetService;
    private readonly ISalaryService _salaryService;
    private readonly ISavingsService _savingsService;
    private readonly IBenefitsService _benefitsService;
    private readonly IUserSettingsService _userSettingsService;
    private readonly IDocumentService _documentService;
    private readonly IBudgetAnalysisAgent _budgetAnalysisAgent;
    private readonly IFeatureAvailabilityService _featureAvailability;

    static DocumentGenerationService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// Creates a new document generation service.
    /// </summary>
    /// <param name="budgetService">The service that provides budget and salary information.</param>
    /// <param name="salaryService">The service that provides imported payslip information.</param>
    /// <param name="savingsService">The service that provides savings accounts and their balance movements.</param>
    /// <param name="benefitsService">The service that provides employer-funded benefit information.</param>
    /// <param name="userSettingsService">The service that provides document protection settings.</param>
    /// <param name="documentService">The service that persists and retrieves finalized budget documents.</param>
    /// <param name="budgetAnalysisAgent">The focused agent that produces optional report narratives.</param>
    /// <param name="featureAvailability">The service that controls optional report capabilities.</param>
    public DocumentGenerationService(
        IBudgetService budgetService,
        ISalaryService salaryService,
        ISavingsService savingsService,
        IBenefitsService benefitsService,
        IUserSettingsService userSettingsService,
        IDocumentService documentService,
        IBudgetAnalysisAgent budgetAnalysisAgent,
        IFeatureAvailabilityService featureAvailability)
    {
        _budgetService = budgetService;
        _salaryService = salaryService;
        _savingsService = savingsService;
        _benefitsService = benefitsService;
        _userSettingsService = userSettingsService;
        _documentService = documentService;
        _budgetAnalysisAgent = budgetAnalysisAgent;
        _featureAvailability = featureAvailability;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GeneratedDocumentInfo>> GetAvailableDocumentsAsync(CancellationToken ct = default)
    {
        var budgets = await _budgetService.GetBudgetsAsync(ct);

        return budgets
            .Where(item => item.IsFinalized)
            .OrderByDescending(item => item.Month)
            .Select(ToInfo)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GeneratedDocumentInfo>> GetDeliverableDocumentsAsync(
        CancellationToken ct = default)
    {
        var budgets = await _budgetService.GetBudgetsAsync(ct);

        return budgets
            .Where(item => item.PeriodEndDate.Date < DateTime.Today)
            .OrderByDescending(item => item.PeriodEndDate)
            .Select(ToInfo)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<GeneratedDocument> GenerateAsync(
        string documentId,
        CancellationToken ct = default)
    {
        return await GenerateAsync(
            budget => GetId(budget) == documentId && budget.IsFinalized,
            null,
            ct);
    }

    /// <inheritdoc />
    public Task<GeneratedDocument> GenerateDeliverableAsync(
        string documentId,
        CancellationToken ct = default)
    {
        return GenerateAsync(
            budget => GetId(budget) == documentId && budget.PeriodEndDate.Date < DateTime.Today,
            null,
            ct);
    }

    /// <inheritdoc />
    public Task<GeneratedDocument> GenerateFinalizedAsync(
        int budgetId,
        CancellationToken ct = default)
    {
        return GenerateAsync(
            budget => budget.Id == budgetId && budget.IsFinalized,
            null,
            ct);
    }

    /// <inheritdoc />
    public Task<GeneratedDocument> GenerateInterimAsync(
        int budgetId,
        DateTime reportThrough,
        CancellationToken ct = default)
    {
        var normalizedReportThrough = reportThrough.Date;
        return GenerateAsync(
            budget => budget.Id == budgetId && budget.IsCommitted && !budget.IsFinalized &&
                budget.PeriodStartDate.Date <= normalizedReportThrough &&
                budget.PeriodEndDate.Date >= normalizedReportThrough,
            normalizedReportThrough,
            ct);
    }

    private async Task<GeneratedDocument> GenerateAsync(
        Func<Budget, bool> selectBudget,
        DateTime? reportThrough,
        CancellationToken ct)
    {
        if (await _userSettingsService.GetDocumentPasswordAsync(ct) == null)
        {
            throw new InvalidOperationException(
                "Set a document password in Settings before viewing documents.");
        }
        var budgets = await _budgetService.GetBudgetsAsync(ct);
        var selectedBudget = budgets.FirstOrDefault(selectBudget)
            ?? throw new KeyNotFoundException("The requested document was not found.");
        var financialSettings = await _userSettingsService.GetFinancialSettingsAsync(ct);
        var spendingAnalysisPeriod = financialSettings?.SpendingAnalysisPeriod
            ?? SpendingAnalysisPeriod.PreviousMonth;
        var savingsContributionPeriod = financialSettings?.SavingsContributionPeriod
            ?? SavingsContributionPeriod.PreviousMonth;
        var configuredReportContent = financialSettings?.ReportContent ?? new BudgetReportContentSettings();
        var includeAiInsights = configuredReportContent.IncludeAiInsights &&
            await _featureAvailability.IsEnabledAsync(FeatureNames.AdvancedBudgetReports, ct);
        var reportContent = configuredReportContent with
        {
            IncludeAiInsights = includeAiInsights
        };
        var storageKey = GetStorageKey(
            selectedBudget,
            spendingAnalysisPeriod,
            savingsContributionPeriod,
            reportContent);
        var retainReport = selectedBudget.IsFinalized && !reportThrough.HasValue &&
            await _featureAvailability.IsEnabledAsync(FeatureNames.PersistBudgetReportDocuments, ct);
        if (retainReport)
        {
            var storedDocument = await _documentService.GetByStorageKeyAsync(storageKey, ct);
            if (storedDocument != null)
            {
                return new GeneratedDocument(
                    storedDocument.FileName,
                    storedDocument.ContentType,
                    storedDocument.Content);
            }
        }

        var paySlip = await _salaryService.GetPaySlipAsync(selectedBudget.Month.AddMonths(-1), ct);
        var salaryBreakdown = paySlip == null ? null : BuildSalaryBreakdown(paySlip);

        var allBudgetItems = await _budgetService.GetBudgetItemsAsync(ct);
        var periodBudgetItems = allBudgetItems
            .Where(item => item.BudgetId == selectedBudget.Id && item.BudgetMonth == selectedBudget.Month && !item.IsComponent)
            .ToList();
        var incomeBudgetItem = periodBudgetItems.FirstOrDefault(IsIncomeSystemBudget);
        var incomeTransactions = incomeBudgetItem == null
            ? Array.Empty<BudgetTransaction>()
            : await _budgetService.GetBudgetItemTransactionsAsync(incomeBudgetItem.Id, ct);
        incomeTransactions = incomeTransactions
            .Where(item => !reportThrough.HasValue || item.Date.Date <= reportThrough.Value)
            .ToList();
        var incomeSources = BuildIncomeSources(
            incomeTransactions,
            salaryBreakdown?.NettPay ?? 0m);
        var budgetItems = periodBudgetItems
            .Where(item => !IsIncomeSystemBudget(item))
            .OrderByDescending(item => item.Amount)
            .ToList();

        var categories = new List<BudgetReportCategory>(budgetItems.Count);

        foreach (var budgetItem in budgetItems)
        {
            ct.ThrowIfCancellationRequested();

            var transactions = await _budgetService.GetBudgetItemTransactionsAsync(budgetItem.Id, ct);
            var expenses = transactions
                .Where(item => !item.IsMoneyIn &&
                    (!reportThrough.HasValue || item.Date.Date <= reportThrough.Value))
                .OrderBy(item => item.Date)
                .ToList();

            categories.Add(new BudgetReportCategory(budgetItem, expenses));
        }

        var previousPeriods = await BuildPreviousPeriodsAsync(
            selectedBudget,
            budgets,
            allBudgetItems,
            GetSpendingAnalysisPeriodCount(spendingAnalysisPeriod),
            ct);
        var savings = new SavingsReportData([], []);
        var savingsProgress = new SavingsProgressReportData(selectedBudget.Month, []);
        if (reportContent.IncludeSavingsBreakdown)
        {
            var savingsAccounts = await _savingsService.GetSavingsAccountsAsync(ct);
            var savingsMovements = await _savingsService.GetAccountMovementsAsync(ct);
            var savingsProgressAsOfDate = reportThrough ?? GetReportMonthEnd(selectedBudget.Month);
            var savingsGoals = await _savingsService.GetGoalsAsOfAsync(savingsProgressAsOfDate, ct);
            savings = BuildSavingsReport(
                selectedBudget,
                savingsAccounts,
                savingsMovements,
                GetSavingsContributionPeriodCount(savingsContributionPeriod),
                reportThrough);
            savingsProgress = BuildSavingsProgressReport(selectedBudget, savingsGoals);
        }
        IReadOnlyList<BenefitsReportData> benefits = [];
        if (reportContent.IncludeBenefits)
        {
            var petrolCards = await _benefitsService.GetPetrolCardsAsync(ct);
            benefits = BuildBenefitsReports(selectedBudget, petrolCards, reportThrough);
        }
        var report = new BudgetReportData(
            selectedBudget,
            categories,
            incomeSources,
            salaryBreakdown,
            previousPeriods,
            savings,
            savingsProgress,
            benefits,
            reportContent,
            reportThrough);
        BudgetAnalysisInsight? analysis = null;
        if (reportContent.IncludeAiInsights)
        {
            analysis = await _budgetAnalysisAgent.AnalyzeAsync(report.ToAnalysisInput(), ct);
        }
        ct.ThrowIfCancellationRequested();
        var unprotectedContent = Document.Create(container => Compose(container, report, analysis, ct)).GeneratePdf();
        ct.ThrowIfCancellationRequested();

        var fileName = reportThrough.HasValue
            ? $"ZakaInsights_Budget_Progress_Report_Through_{reportThrough.Value:dd_MMMM_yyyy}.pdf"
            : $"ZakaInsights_Budget_Report_{selectedBudget.Month:MMMM_yyyy}.pdf";
        await using var contentStream = new MemoryStream(unprotectedContent, writable: false);
        if (!retainReport)
        {
            var protectedDocument = await _documentService.ProtectGeneratedAsync(
                contentStream,
                fileName,
                ContentType,
                ct);
            return new GeneratedDocument(
                protectedDocument.FileName,
                protectedDocument.ContentType,
                protectedDocument.Content);
        }

        var storedDocumentId = await _documentService.SaveGeneratedAsync(
            contentStream,
            fileName,
            ContentType,
            DocumentType.BudgetDocument,
            BudgetsFolder,
            "Report",
            selectedBudget.Month,
            storageKey,
            ct);
        var savedDocument = await _documentService.GetAsync(storedDocumentId, ct);
        return new GeneratedDocument(
            savedDocument.FileName,
            savedDocument.ContentType,
            savedDocument.Content);
    }

    private async Task<IReadOnlyList<BudgetPreviousPeriod>> BuildPreviousPeriodsAsync(
        Budget currentBudget,
        IReadOnlyList<Budget> budgets,
        IReadOnlyList<BudgetItem> allBudgets,
        int periodCount,
        CancellationToken ct)
    {
        var previousBudgets = budgets
            .Where(item => item.PeriodEndDate < currentBudget.PeriodStartDate)
            .OrderByDescending(item => item.PeriodEndDate)
            .Take(periodCount)
            .ToList();
        var periods = new List<BudgetPreviousPeriod>(previousBudgets.Count);

        foreach (var previousBudget in previousBudgets)
        {
            ct.ThrowIfCancellationRequested();
            var previousBudgetItems = allBudgets
                .Where(item => item.BudgetId == previousBudget.Id &&
                    item.BudgetMonth == previousBudget.Month &&
                    !item.IsComponent &&
                    !IsIncomeSystemBudget(item))
                .ToList();
            var totalSpend = 0m;
            foreach (var budgetItem in previousBudgetItems)
            {
                ct.ThrowIfCancellationRequested();
                totalSpend += (await _budgetService.GetBudgetItemTransactionsAsync(budgetItem.Id, ct))
                    .Where(item => !item.IsMoneyIn)
                    .Sum(item => item.Amount);
            }

            var totalBudget = previousBudgetItems.Sum(item => item.Amount);
            periods.Add(new BudgetPreviousPeriod(
                previousBudget.Month,
                totalBudget,
                totalSpend,
                totalSpend - totalBudget));
        }

        periods.Reverse();
        return periods;
    }

    private static SavingsReportData BuildSavingsReport(
        Budget budget,
        IReadOnlyList<SavingsAccountInfo> accounts,
        IReadOnlyList<SavingsAccountMovement> movements,
        int periodCount,
        DateTime? reportThrough)
    {
        var reportMonth = new DateTime(budget.Month.Year, budget.Month.Month, 1);
        var finalMonth = reportMonth;
        var months = Enumerable.Range(0, periodCount)
            .Select(index => finalMonth.AddMonths(index - periodCount + 1))
            .ToList();
        var movementsByAccount = movements
            .GroupBy(movement => movement.AccountNumber, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(movement => movement.Date).ToList(),
                StringComparer.OrdinalIgnoreCase);
        var duplicateNames = accounts
            .GroupBy(
                account => string.IsNullOrWhiteSpace(account.DisplayName)
                    ? "Savings account"
                    : account.DisplayName.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var reportAccounts = new List<SavingsReportAccount>(accounts.Count);

        foreach (var account in accounts)
        {
            var displayName = string.IsNullOrWhiteSpace(account.DisplayName)
                ? "Savings account"
                : account.DisplayName.Trim();
            if (duplicateNames.Contains(displayName))
            {
                var accountSuffix = account.AccountNumber.Length <= 4
                    ? account.AccountNumber
                    : account.AccountNumber[^4..];
                displayName = $"{displayName} (...{accountSuffix})";
            }

            movementsByAccount.TryGetValue(account.AccountNumber, out var accountMovements);
            accountMovements ??= [];
            var monthEndBalances = months
                .Select(month => GetSavingsBalanceAt(
                    account.CurrentBalance,
                    accountMovements,
                    reportThrough.HasValue && month.Year == reportMonth.Year && month.Month == reportMonth.Month
                        ? reportThrough.Value.AddDays(1)
                        : month.AddMonths(1)))
                .ToList();

            reportAccounts.Add(new SavingsReportAccount(
                account.AccountNumber,
                displayName,
                monthEndBalances[^1],
                monthEndBalances));
        }

        return new SavingsReportData(
            months,
            reportAccounts
                .OrderByDescending(account => account.ReportBalance)
                .ThenBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
                .ToList());
    }

    private static decimal GetSavingsBalanceAt(
        decimal currentBalance,
        IReadOnlyList<SavingsAccountMovement> movements,
        DateTime exclusiveEnd)
    {
        var reportedBalance = movements
            .Where(movement => movement.Date < exclusiveEnd && movement.Balance.HasValue)
            .LastOrDefault();
        if (reportedBalance != null)
        {
            return reportedBalance.Balance!.Value;
        }

        var laterNetMovement = movements
            .Where(movement => movement.Date >= exclusiveEnd)
            .Sum(movement => movement.NetAmount);
        return currentBalance - laterNetMovement;
    }

    private static SavingsProgressReportData BuildSavingsProgressReport(
        Budget budget,
        IReadOnlyList<SavingsGoal> goals)
    {
        var reportMonthStart = new DateTime(budget.Month.Year, budget.Month.Month, 1);
        var reportMonthEnd = GetReportMonthEnd(budget.Month);

        var progressGoals = goals
            .Where(goal =>
                goal.CreatedAtUtc.Date <= reportMonthEnd &&
                goal.StartDate.Date <= reportMonthEnd &&
                goal.TargetDate.Date >= reportMonthStart)
            .Select(goal => new SavingsProgressGoal(
                goal.Name,
                goal.TargetAmount,
                goal.SavedAmount))
            .OrderByDescending(goal => goal.SavedAmount)
            .ThenBy(goal => goal.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new SavingsProgressReportData(reportMonthStart, progressGoals);
    }

    private static DateTime GetReportMonthEnd(DateTime month)
    {
        var reportMonthStart = new DateTime(month.Year, month.Month, 1);
        return reportMonthStart.AddMonths(1).AddDays(-1);
    }

    private static IReadOnlyList<BudgetIncomeSource> BuildIncomeSources(
        IReadOnlyList<BudgetTransaction> transactions,
        decimal salaryIncome)
    {
        var incomeSources = transactions
            .Where(transaction => transaction.IsMoneyIn && transaction.Amount > 0m)
            .Select(transaction => new
            {
                Category = string.IsNullOrWhiteSpace(transaction.Category)
                    ? "Other Income"
                    : transaction.Category.Trim(),
                transaction.Amount
            })
            .GroupBy(transaction => transaction.Category, StringComparer.OrdinalIgnoreCase)
            .Select(group => new BudgetIncomeSource(
                group.Key,
                group.Sum(transaction => transaction.Amount)))
            .ToList();

        if (salaryIncome > 0m)
        {
            incomeSources.Add(new BudgetIncomeSource("Salary", salaryIncome));
        }

        return incomeSources
            .OrderByDescending(source => source.Amount)
            .ThenBy(source => source.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string GetTransactionBreakdownName(BudgetTransaction transaction)
    {
        if (!string.IsNullOrWhiteSpace(transaction.Name))
        {
            return transaction.Name.Trim();
        }

        return string.IsNullOrWhiteSpace(transaction.Category)
            ? string.Empty
            : transaction.Category.Trim();
    }

    private static bool IsIncomeSystemBudget(BudgetItem budget) =>
        budget.IsSystemGenerated &&
        string.Equals(budget.Name, IncomeSystemBudgetName, StringComparison.OrdinalIgnoreCase);

    private static BudgetSalaryBreakdown BuildSalaryBreakdown(PaySlip paySlip) =>
        new(
            paySlip.CostToCompany,
            paySlip.GrossPay,
            paySlip.NettPay,
            paySlip.CostToCompanyItems.Select(ToSalaryLineItem).ToList(),
            paySlip.Earnings.Select(ToSalaryLineItem).ToList(),
            paySlip.Deductions.Select(ToSalaryLineItem).ToList());

    private static BudgetSalaryLineItem ToSalaryLineItem(PaySlipItem item) =>
        new(
            string.IsNullOrWhiteSpace(item.Description) ? item.Name : item.Description.Trim(),
            item.Amount);

    private static IReadOnlyList<BenefitsReportData> BuildBenefitsReports(
        Budget budget,
        IReadOnlyList<PetrolCardBenefit> petrolCards,
        DateTime? reportThrough)
    {
        return petrolCards
            .Select(card =>
            {
                var statement = card.Statements
                    .Where(item => item.StatementMonth.Year == budget.Month.Year &&
                        item.StatementMonth.Month == budget.Month.Month)
                    .OrderByDescending(item => item.UploadedAtUtc)
                    .FirstOrDefault();

                if (statement == null)
                {
                    return null;
                }

                var usageTrend = card.Statements
                    .Where(item => item.StatementMonth <= statement.StatementMonth)
                    .OrderByDescending(item => item.StatementMonth)
                    .Take(6)
                    .OrderBy(item => item.StatementMonth)
                    .Select(item => new BenefitsUsagePoint(
                        item.StatementMonth,
                        item.Usage.LitresFuelled))
                    .ToList();

                var transactions = statement.Transactions
                    .Where(item => !reportThrough.HasValue ||
                        item.TransactionDate.Date <= reportThrough.Value)
                    .OrderBy(item => item.TransactionDate)
                    .ThenBy(item => item.Id)
                    .ToList();

                return new BenefitsReportData(
                    card.CompanyLimit,
                    reportThrough.HasValue
                        ? transactions.Sum(item => item.TotalAmount)
                        : statement.TotalAmount,
                    statement.Vehicle,
                    transactions,
                    usageTrend);
            })
            .Where(item => item != null)
            .Cast<BenefitsReportData>()
            .ToList();
    }

    private static void Compose(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        CoverPage(document, report, analysis, ct);
        if (analysis != null)
        {
            KeyInsightsPage(document, report, analysis, ct);
        }
        OverviewPage(document, report, analysis, ct);
        if (report.ReportContent.IncludeIncomeBreakdown)
        {
            IncomePage(document, report, ct);
        }
        CategoryPage(document, report, ct);
        SpendingAnalysisPage(document, report, analysis, ct);
        DailySpendPages(document, report, analysis, ct);
        if (report.ReportContent.IncludeSavingsBreakdown)
        {
            SavingsAccountHealthPage(document, report, ct);
            SavingsProgressPage(document, report, ct);
        }
        if (report.ReportContent.IncludeBenefits)
        {
            BenefitsPages(document, report, ct);
        }
        if (report.ReportContent.IncludeTransactionsBreakdown)
        {
            TransactionPages(document, report, ct);
        }
        if (analysis != null)
        {
            RecommendationsPage(document, report, analysis, ct);
        }
    }

    private static void CoverPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report, "BUDGET REPORT");
            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                ReportHero(column, report);
                column.Item().PaddingTop(14).Element(container => MetricCards(container, report));

                if (analysis != null)
                {
                    column.Item().PaddingTop(18).Text("Executive summary").FontSize(20).Bold();
                    column.Item().PaddingTop(10).Element(container => NarrativeTable(container, analysis.ExecutiveSummary));
                }
            });
        });
    }

    private static void OverviewPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();

                SectionHeading(
                    column,
                    "Budget performance overview",
                    "Planned spending, actual spending and the distribution of main category budgets.");

                column.Item()
                    .AspectRatio(700f / 350f)
                    .Svg(BuildBudgetActualChart(report))
                    .FitArea();

                column.Item().Text("Budget breakdown").FontSize(14).Bold();
                column.Item().PaddingTop(4).Text("Main category budgets only. Sub-budgets are excluded.")
                    .FontSize(8).FontColor(Muted);
                column.Item().AspectRatio(700f / 205f)
                    .Svg(BuildBudgetBreakdownChart(report))
                    .FitArea();

                if (analysis != null && !string.IsNullOrWhiteSpace(analysis.PerformanceInterpretation))
                {
                    column.Item().PaddingTop(4).Element(container => InterpretationBox(
                        container,
                        analysis.PerformanceInterpretation));
                }

                column.Item().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.RelativeColumn(); columns.RelativeColumn(1.1f); });
                    table.Header(header => { DarkHeader(header.Cell(), "Calculated finding"); DarkHeader(header.Cell(), "Result"); });
                    foreach (var finding in report.CalculatedFindings)
                    {
                        DataCell(table.Cell(), finding.Title, Soft);
                        DataCell(table.Cell(), finding.Result, "#FFFFFF");
                    }
                });
            });
        });
    }

    private static void IncomePage(
        IDocumentContainer document,
        BudgetReportData report,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                SectionHeading(column, "Income breakdown", "Income recorded during the budget period.");

                column.Item().PaddingTop(12).Row(row =>
                {
                    row.Spacing(8);
                    IncomeMetricCard(row.RelativeItem(), "TOTAL INCOME", Money(report.Income), Ink);
                    IncomeMetricCard(row.RelativeItem(), "INCOME SOURCES", report.IncomeSources.Count.ToString(), Green);
                    IncomeMetricCard(row.RelativeItem(), "LARGEST SOURCE", Percent(report.LargestIncomeSourceAmount, report.Income), Green);
                });

                column.Item().PaddingTop(28).Text("Income source details").FontSize(14).Bold();
                column.Item().PaddingTop(14).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.3f);
                        columns.RelativeColumn();
                        columns.RelativeColumn(.95f);
                    });

                    table.Header(header =>
                    {
                        DarkHeader(header.Cell(), "Income source");
                        DarkHeader(header.Cell(), "Amount");
                        DarkHeader(header.Cell(), "Share of total");
                    });

                    var index = 0;
                    foreach (var source in report.IncomeSources)
                    {
                        ct.ThrowIfCancellationRequested();
                        var background = index++ % 2 == 0 ? "#FFFFFF" : Soft;
                        DataCell(table.Cell(), source.Name, background);
                        DataCell(table.Cell(), Money(source.Amount), background);
                        DataCell(table.Cell(), Percent(source.Amount, report.Income), background);
                    }

                    IncomeTotalCell(table.Cell(), "Total income");
                    IncomeTotalCell(table.Cell(), Money(report.Income));
                    IncomeTotalCell(table.Cell(), report.Income > 0m ? "100.0%" : "0.0%");
                });

                if (report.SalaryBreakdown != null)
                {
                    column.Item().PaddingTop(14).Text("Salary breakdown").FontSize(14).Bold();
                    column.Item().PaddingTop(7).Text(
                            "Breakdown of cost to company, earnings, deductions and resulting nett salary.")
                        .FontSize(9)
                        .FontColor(Muted);
                    column.Item().PaddingTop(16).Element(container => SalaryBreakdownTables(
                        container,
                        report.SalaryBreakdown,
                        ct));
                }
            });
        });
    }

    private static void BenefitsPages(
        IDocumentContainer document,
        BudgetReportData report,
        CancellationToken ct)
    {
        foreach (var benefit in report.Benefits)
        {
            document.Page(page =>
            {
                PageDefaults(page, report);

                page.Content().Column(column =>
                {
                    ct.ThrowIfCancellationRequested();
                    SectionHeading(
                        column,
                        "Benefits overview",
                        "Employer-funded petrol-card usage and vehicle activity for the budget period.");

                    column.Item().PaddingTop(10).Row(row =>
                    {
                        row.Spacing(7);
                        BenefitMetricCard(
                            row.RelativeItem(),
                            "COMPANY LIMIT",
                            Money(benefit.CompanyLimit),
                            "Employer-funded monthly benefit",
                            PurpleAccent);
                        BenefitMetricCard(
                            row.RelativeItem(),
                            "STATEMENT TOTAL",
                            Money(benefit.StatementTotal),
                            $"{Percent(benefit.StatementTotal, benefit.CompanyLimit)} of company limit",
                            Ink);
                        BenefitMetricCard(
                            row.RelativeItem(),
                            "EMPLOYEE CONTRIBUTION",
                            Money(benefit.EmployeeContribution),
                            benefit.EmployeeContribution > 0m
                                ? "Amount above the company limit"
                                : "No amount above the limit",
                            Green);
                        BenefitMetricCard(
                            row.RelativeItem(),
                            "AVAILABLE BENEFIT",
                            Money(benefit.AvailableBenefit),
                            $"{Percent(benefit.AvailableBenefit, benefit.CompanyLimit)} remaining",
                            Green);
                    });

                    column.Item().PaddingTop(22).Text("Petrol card performance").FontSize(16).Bold();
                    column.Item().PaddingTop(10).Element(container => BenefitVehicleCard(
                        container,
                        benefit.Vehicle));

                    column.Item().PaddingTop(20).Text("Statement summary").FontSize(16).Bold();
                    column.Item().PaddingTop(10).Element(container => BenefitTransactionTable(
                        container,
                        benefit,
                        ct));

                    column.Item().PaddingTop(20).Text("Fuel usage trend").FontSize(16).Bold();
                    column.Item()
                        .PaddingTop(8)
                        .AspectRatio(700f / 265f)
                        .Svg(BuildBenefitsUsageChart(benefit.UsageTrend))
                        .FitArea();
                });
            });
        }
    }

    private static void CategoryPage(IDocumentContainer document, BudgetReportData report, CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                SectionHeading(
                    column,
                    "Category performance",
                    "Budget, actual spend and utilisation for every category.\nIndented rows show how much each subcategory contributed within its parent category.");

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.05f);
                        columns.RelativeColumn(.9f);
                        columns.RelativeColumn(.82f);
                        columns.RelativeColumn(.9f);
                        columns.RelativeColumn(.9f);
                        columns.RelativeColumn(.68f);
                        columns.RelativeColumn(.88f);
                    });

                    table.Header(header =>
                    {
                        DarkHeader(header.Cell(), "Category");
                        DarkHeader(header.Cell(), "Allocation");
                        DarkHeader(header.Cell(), "Target");
                        DarkHeader(header.Cell(), "Actual");
                        DarkHeader(header.Cell(), "Variance");
                        DarkHeader(header.Cell(), "Usage");
                        DarkHeader(header.Cell(), "Status");
                    });

                    var parentRowIndex = 0;
                    foreach (var category in report.Categories)
                    {
                        ct.ThrowIfCancellationRequested();

                        var parentBackground = parentRowIndex++ % 2 == 0 ? Soft : "#E8E8ED";
                        ParentCategoryDataCell(table.Cell(), category.Name, parentBackground);
                        ParentCategoryDataCell(table.Cell(), category.AllocationLabel(report.Income), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), category.BudgetLabel, parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), Money(category.Actual), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), category.VarianceLabel, parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), category.UsageLabel, parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), category.StatusLabel, parentBackground, false, category.StatusColor);

                        foreach (var subcategory in category.Transactions
                            .Where(item => !string.IsNullOrWhiteSpace(GetTransactionBreakdownName(item)) &&
                                !string.Equals(
                                    GetTransactionBreakdownName(item),
                                    category.Name,
                                    StringComparison.OrdinalIgnoreCase))
                            .GroupBy(GetTransactionBreakdownName, StringComparer.OrdinalIgnoreCase)
                            .Select(group => new { Name = group.Key, Amount = group.Sum(item => item.Amount) })
                            .OrderByDescending(item => item.Amount))
                        {
                            SubcategoryNameCell(table.Cell(), subcategory.Name);
                            CategoryDataCell(table.Cell(), string.Empty, "#FFFFFF");
                            CategoryDataCell(table.Cell(), string.Empty, "#FFFFFF");
                            CategoryDataCell(table.Cell(), Money(subcategory.Amount), "#FFFFFF", true);
                            CategoryDataCell(table.Cell(), string.Empty, "#FFFFFF");
                            CategoryDataCell(table.Cell(), Percent(subcategory.Amount, category.BudgetAmount), "#FFFFFF", true);
                            CategoryDataCell(table.Cell(), string.Empty, "#FFFFFF");
                        }
                    }
                });

            });
        });
    }

    private static void DailySpendPages(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                SectionHeading(
                    column,
                    "Daily spending",
                    $"Daily spending from {report.Budget.PeriodStartDate:dd MMMM yyyy} through {report.ReportThrough:dd MMMM yyyy}.");

                column.Item()
                    .AspectRatio(700f / 340f)
                    .Svg(BuildDailyChart(report.DailySpend))
                    .FitArea();

                column.Item().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        DarkHeader(header.Cell(), "Highest-spend date");
                        DarkHeader(header.Cell(), "Daily spend");
                        DarkHeader(header.Cell(), "Share of total");
                    });

                    var index = 0;
                    foreach (var day in report.DailySpendRows.OrderByDescending(item => item.Amount).Take(6))
                    {
                        ct.ThrowIfCancellationRequested();

                        var background = index++ % 2 == 0 ? "#FFFFFF" : PurpleLight;
                        DataCell(table.Cell(), day.Date.ToString("dd MMM yyyy"), background);
                        DataCell(table.Cell(), Money(day.Amount), background, true);
                        DataCell(table.Cell(), Percent(day.Amount, report.TotalSpend), background, true);
                    }
                });

                if (analysis != null && !string.IsNullOrWhiteSpace(analysis.DailyPatternInterpretation))
                {
                    column.Item().PaddingTop(12).Element(container => InsightBox(container, "What the daily pattern shows", analysis.DailyPatternInterpretation, Soft, Border));
                }
            });
        });
    }

    private static void SavingsAccountHealthPage(
        IDocumentContainer document,
        BudgetReportData report,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                SectionHeading(
                    column,
                    "Savings account health",
                    $"Savings trends and balances across {report.Savings.Accounts.Count} savings {AccountLabel(report.Savings.Accounts.Count)}.");

                column.Item()
                    .PaddingTop(10)
                    .Height(70)
                    .Background(Soft)
                    .Border(.5f)
                    .BorderColor(Border)
                    .CornerRadius(8)
                    .PaddingHorizontal(16)
                    .PaddingVertical(11)
                    .Column(card =>
                    {
                        card.Item().Text($"Total savings · {report.Savings.AsOfMonth:MMMM yyyy}").FontSize(9).FontColor(Muted);
                        card.Item().PaddingTop(5).Text(Money(report.Savings.TotalBalance)).FontSize(22).ExtraBold();
                    });

                column.Item().PaddingTop(20).Text("Overall savings movement").FontSize(14).Bold();
                column.Item().PaddingTop(3)
                    .Text("Total savings balance across all accounts over time.")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item()
                    .PaddingTop(6)
                    .AspectRatio(700f / 135f)
                    .Svg(BuildOverallSavingsMovementChart(report.Savings))
                    .FitArea();

                column.Item().PaddingTop(8).Text("Account health trend").FontSize(14).Bold();
                column.Item().PaddingTop(3)
                    .Text("Savings balance for each account over time.")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item()
                    .PaddingTop(6)
                    .AspectRatio(700f / 230f)
                    .Svg(BuildSavingsAccountHealthChart(report.Savings))
                    .FitArea();

                column.Item().PaddingTop(10).Text("Savings position").FontSize(14).Bold();
                column.Item().PaddingTop(3)
                    .Text($"Savings balance by account for {report.Savings.AsOfMonth:MMMM yyyy}.")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item()
                    .PaddingTop(6)
                    .AspectRatio(700f / 200f)
                    .Svg(BuildSavingsPositionChart(report.Savings))
                    .FitArea();
            });
        });
    }

    private static void SavingsProgressPage(
        IDocumentContainer document,
        BudgetReportData report,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                SectionHeading(
                    column,
                    "Savings progress",
                    "Progress toward the targets set for each savings goal.");

                column.Item()
                    .PaddingTop(3)
                    .Element(container => SavingsProgressSummaryCards(container, report.SavingsProgress));
                column.Item().PaddingTop(12).Text("Goal progress").FontSize(14).Bold();
                column.Item().PaddingTop(3)
                    .Text($"Target and saved amounts as at {report.SavingsProgress.AsOfMonth:MMMM yyyy}.")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item().PaddingTop(7).Element(container => SavingsProgressTable(container, report.SavingsProgress, ct));

                column.Item().PaddingTop(22).Text("Savings allocation").FontSize(14).Bold();
                column.Item().PaddingTop(3)
                    .Text("How the current savings balance is distributed across goals.")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item()
                    .PaddingTop(10)
                    .AspectRatio(700f / 230f)
                    .Svg(BuildSavingsAllocationChart(report.SavingsProgress))
                    .FitArea();
            });
        });
    }

    private static void SavingsProgressSummaryCards(
        IContainer container,
        SavingsProgressReportData progress)
    {
        var shortfall = Math.Max(0m, progress.TotalTarget - progress.TotalSaved);
        var overTarget = Math.Max(0m, progress.TotalSaved - progress.TotalTarget);
        var gapLabel = progress.TotalSaved < progress.TotalTarget
            ? "Shortfall"
            : progress.TotalSaved > progress.TotalTarget
                ? "Ahead of target"
                : "On target";
        var gapValue = progress.TotalSaved < progress.TotalTarget
            ? shortfall
            : overTarget;
        var gapColor = progress.TotalSaved < progress.TotalTarget ? Red : Green;
        var achievement = progress.TotalTarget <= 0m
            ? 0m
            : progress.TotalSaved / progress.TotalTarget * 100m;

        container.Row(row =>
        {
            row.Spacing(7);
            SavingsProgressSummaryCard(row.RelativeItem(), "Savings target", Money(progress.TotalTarget), PurpleAccent);
            SavingsProgressSummaryCard(row.RelativeItem(), "Actual saved/invested", Money(progress.TotalSaved), Ink);
            SavingsProgressSummaryCard(row.RelativeItem(), gapLabel, Money(gapValue), gapColor);
            SavingsProgressSummaryCard(row.RelativeItem(), "Goal achievement", $"{achievement:0.0}%", Ink);
        });
    }

    private static void SavingsProgressSummaryCard(
        IContainer container,
        string label,
        string value,
        string valueColor)
    {
        container
            .Height(52)
            .Background(Soft)
            .Border(.75f)
            .BorderColor(Border)
            .CornerRadius(3)
            .PaddingHorizontal(7)
            .PaddingVertical(5)
            .Column(column =>
            {
                column.Item().Text(label).FontSize(6.5f).FontColor(Muted);
                column.Item().PaddingTop(4).Text(value).FontSize(12).Bold().FontColor(valueColor);
            });
    }

    private static void SavingsProgressTable(
        IContainer container,
        SavingsProgressReportData progress,
        CancellationToken ct)
    {
        if (progress.Goals.Count == 0)
        {
            container
                .Height(60)
                .Background(Soft)
                .Border(.5f)
                .BorderColor(Border)
                .CornerRadius(8)
                .AlignCenter()
                .AlignMiddle()
                .Text("No savings goals were active during this report period.")
                .FontSize(9)
                .FontColor(Muted);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2.2f);
                columns.RelativeColumn(1.25f);
                columns.RelativeColumn(1.35f);
                columns.RelativeColumn(2.1f);
            });

            table.Header(header =>
            {
                DarkHeader(header.Cell(), "Goal");
                DarkHeader(header.Cell(), "Target");
                DarkHeader(header.Cell(), "Saved");
                DarkHeader(header.Cell(), "Progress");
            });

            for (var index = 0; index < progress.Goals.Count; index++)
            {
                ct.ThrowIfCancellationRequested();
                var goal = progress.Goals[index];
                var background = index % 2 == 0 ? "#FFFFFF" : Soft;
                SavingsProgressTextCell(table.Cell(), goal.Name, background);
                SavingsProgressTextCell(table.Cell(), Money(goal.TargetAmount), background, true);
                SavingsProgressTextCell(table.Cell(), Money(goal.SavedAmount), background, true);
                SavingsProgressCell(table.Cell(), goal, background);
            }

            var totalBackground = PurpleLight;
            SavingsProgressTextCell(table.Cell(), "Total", totalBackground, bold: true);
            SavingsProgressTextCell(table.Cell(), Money(progress.TotalTarget), totalBackground, true, true);
            SavingsProgressTextCell(table.Cell(), Money(progress.TotalSaved), totalBackground, true, true);
            SavingsProgressCell(table.Cell(), new SavingsProgressGoal("Total", progress.TotalTarget, progress.TotalSaved), totalBackground, true);
        });
    }

    private static void SavingsProgressTextCell(
        IContainer container,
        string text,
        string background,
        bool right = false,
        bool bold = false)
    {
        var cell = container
            .Background(background)
            .Border(.35f)
            .BorderColor(Border)
            .PaddingHorizontal(6)
            .PaddingVertical(5);
        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);
        descriptor.FontSize(7.5f);

        if (bold)
        {
            descriptor.Bold();
        }
    }

    private static void SavingsProgressCell(
        IContainer container,
        SavingsProgressGoal goal,
        string background,
        bool bold = false)
    {
        var progress = goal.ProgressPercentage;
        var fillColor = progress >= 100m
            ? Green
            : progress >= 60m
                ? Green
                : progress >= 30m
                    ? Orange
                    : Red;

        container
            .Background(background)
            .Border(.35f)
            .BorderColor(Border)
            .PaddingHorizontal(5)
            .PaddingVertical(5)
            .Row(row =>
            {
                row.RelativeItem().PaddingTop(3).Height(7).Row(bar =>
                {
                    var boundedProgress = Math.Min(100m, progress);
                    if (boundedProgress > 0m)
                    {
                        bar.RelativeItem((float)boundedProgress).Background(fillColor);
                    }

                    if (boundedProgress < 100m)
                    {
                        bar.RelativeItem((float)(100m - boundedProgress)).Background("#E6E7EC");
                    }
                });
                var descriptor = row.ConstantItem(38).AlignRight().Text($"{progress:0.0}%").FontSize(7);
                if (bold)
                {
                    descriptor.Bold();
                }
                else
                {
                    descriptor.SemiBold();
                }
            });
    }

    private static string AccountLabel(int count) => count == 1 ? "account" : "accounts";

    private static void TransactionPages(IDocumentContainer document, BudgetReportData report, CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report, transactionAppendix: true);

            page.Content().Column(column =>
            {
                foreach (var category in report.TransactionCategories)
                {
                    ct.ThrowIfCancellationRequested();

                    column.Item().PaddingTop(8).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(3.4f);
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell()
                                .ColumnSpan(3)
                                .Element(container => TransactionCategoryHeader(container, category));

                            DarkHeader(header.Cell(), "Date");
                            DarkHeader(header.Cell(), "Description");
                            DarkHeader(header.Cell(), "Amount");
                        });

                        var index = 0;
                        foreach (var transaction in category.Transactions)
                        {
                            ct.ThrowIfCancellationRequested();

                            var background = index++ % 2 == 0 ? "#FFFFFF" : Soft;
                            DataCell(table.Cell(), transaction.Date.ToString("dd MMM yyyy"), background);
                            DataCell(table.Cell(), transaction.Description, background);
                            DataCell(table.Cell(), Money(transaction.Amount), background, true);
                        }

                        TransactionTotalCell(table.Cell(), string.Empty);
                        TransactionTotalCell(table.Cell(), "Category total", true);
                        TransactionTotalCell(table.Cell(), Money(category.Actual), true);
                    });
                }
            });
        });
    }

    private static void KeyInsightsPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);
            page.Content().Column(column =>
            {
                SectionHeading(column, "Key insights", "A closer look at the spending patterns that shaped the month.");
                foreach (var item in analysis.KeyInsights.Take(6))
                {
                    ct.ThrowIfCancellationRequested();
                    var (background, border) = ToneColors(item.Tone);
                    column.Item().PaddingTop(5).Element(container => InsightBox(container, item.Title, item.Content, background, border));
                }
                if (analysis.SpendingHighlights.Count > 0)
                {
                    column.Item().PaddingTop(12).Text("Spending highlights").FontSize(16).Bold();
                    column.Item().PaddingTop(8).Element(container => NarrativeTable(container, analysis.SpendingHighlights));
                }
            });
        });
    }

    private static void SpendingAnalysisPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);
            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                SectionHeading(column, "Spending analysis", report.SpendingAnalysisDescription);
                column.Item().AspectRatio(700f / 310f).Svg(BuildPeriodComparisonChart(report)).FitArea();
                column.Item().PaddingTop(12).Element(container => PeriodComparisonTable(container, report));
                if (analysis != null && !string.IsNullOrWhiteSpace(analysis.ComparisonSummary))
                {
                    column.Item().PaddingTop(14).Element(container => InsightBox(container, "Comparison summary", analysis.ComparisonSummary, Soft, Border));
                }
            });
        });
    }

    private static void RecommendationsPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);
            page.Content().Column(column =>
            {
                SectionHeading(column, "Recommendations", "A retrospective on what went well and where to improve next period.");
                foreach (var item in analysis.Recommendations.Take(4))
                {
                    ct.ThrowIfCancellationRequested();
                    var (background, border) = ToneColors(item.Tone);
                    column.Item().PaddingTop(8).Element(container => InsightBox(container, item.Title, item.Content, background, border));
                }
                column.Item().PaddingTop(8).Element(container => InsightBox(container, "Next-period focus", analysis.NextPeriodFocus, Soft, Border));
            });
        });
    }

    private static void ReportHero(ColumnDescriptor column, BudgetReportData report)
    {
        column.Item().PaddingTop(16).Background(Ink).Padding(18).Row(row =>
        {
            row.RelativeItem(2).Column(left =>
            {
                left.Item().Text("BUDGET INSIGHT REPORT").FontSize(9).FontColor(Colors.White);
                left.Item().PaddingTop(8).Text(report.Budget.Month.ToString("MMMM yyyy")).FontSize(20).Bold().FontColor(Colors.White);
                left.Item().PaddingTop(18).Text($"Budget period: {report.Budget.PeriodStartDate:dd MMMM yyyy} - {report.Budget.PeriodEndDate:dd MMMM yyyy}").FontSize(8).FontColor(Colors.White);
                if (report.IsInterim)
                {
                    left.Item().PaddingTop(4).Text($"Progress tracked through: {report.ReportThrough:dd MMMM yyyy}").FontSize(8).Bold().FontColor(Colors.White);
                }
            });
            row.RelativeItem()
                .BorderLeft(.5f)
                .BorderColor("#4A4A4A")
                .PaddingLeft(18)
                .Column(right =>
                {
                    right.Item().Text("BUDGET RESULT").FontSize(9).FontColor(Colors.White);
                    right.Item().PaddingTop(8).Text(report.ResultHeadline).FontSize(18).Bold().FontColor(Colors.White);
                    right.Item().PaddingTop(18).Text($"{report.ResultDetail}.").FontSize(8).FontColor(Colors.White);
                });
        });
    }

    private static void MetricCards(IContainer container, BudgetReportData report)
    {
        container.Row(row =>
        {
            row.Spacing(7);
            MetricCard(row.RelativeItem(), "INCOME", report.Income, "Total income for the period", Soft, Ink);
            MetricCard(row.RelativeItem(), "BUDGETED", report.TotalBudget, PercentOfIncome(report.TotalBudget, report.Income), Soft, Ink);
            MetricCard(row.RelativeItem(), "ACTUAL SPEND", report.TotalSpend, PercentOfIncome(report.TotalSpend, report.Income), Soft, Red);
            MetricCard(row.RelativeItem(), "CASH REMAINING", report.CashRemaining, PercentOfIncome(report.CashRemaining, report.Income), Soft, report.CashRemaining < 0 ? Red : Green);
        });
    }

    private static void NarrativeTable(IContainer container, IReadOnlyList<BudgetAnalysisNarrative> rows)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns => { columns.ConstantColumn(135); columns.RelativeColumn(); });
            foreach (var row in rows) { DataCell(table.Cell(), row.Title, Soft, false); DataCell(table.Cell(), row.Content, "#FFFFFF"); }
        });
    }

    private static void InsightBox(IContainer container, string title, string content, string background, string border)
    {
        container.Background(background).Border(1).BorderColor(border).CornerRadius(10).Padding(12).Column(column =>
        {
            column.Item().Text(title).FontSize(10).Bold();
            column.Item().PaddingTop(7).Text(content).FontSize(8.5f).LineHeight(1.25f);
        });
    }

    private static (string Background, string Border) ToneColors(string tone) => tone.ToLowerInvariant() switch
    {
        "positive" => (GreenLight, Green),
        "warning" or "negative" => (RedLight, Red),
        "focus" => (PurpleLight, PurpleAccent),
        _ => (Soft, Border)
    };

    private static void PeriodComparisonTable(IContainer container, BudgetReportData report)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns => { columns.RelativeColumn(); columns.RelativeColumn(); columns.RelativeColumn(); columns.RelativeColumn(1.2f); });
            table.Header(header => { DarkHeader(header.Cell(), "Month"); DarkHeader(header.Cell(), "Budget"); DarkHeader(header.Cell(), "Actual spend"); DarkHeader(header.Cell(), "Budget result"); });
            foreach (var period in report.PreviousPeriods)
            {
                DataCell(table.Cell(), period.Month.ToString("MMMM yyyy"), "#FFFFFF");
                DataCell(table.Cell(), Money(period.TotalBudget), "#FFFFFF");
                DataCell(table.Cell(), Money(period.TotalSpend), "#FFFFFF");
                DataCell(table.Cell(), VarianceLabel(period.Variance), "#FFFFFF");
            }
            DataCell(table.Cell(), report.Budget.Month.ToString("MMMM yyyy"), PurpleLight);
            DataCell(table.Cell(), Money(report.TotalBudget), PurpleLight);
            DataCell(table.Cell(), Money(report.TotalSpend), PurpleLight);
            DataCell(table.Cell(), VarianceLabel(report.Variance), PurpleLight);
        });
    }

    private static string BuildPeriodComparisonChart(BudgetReportData report)
    {
        var values = report.PreviousPeriods
            .Select(period => (period.Month.ToString("MMM yyyy"), period.TotalBudget, period.TotalSpend))
            .Append((report.Budget.Month.ToString("MMM yyyy"), report.TotalBudget, report.TotalSpend))
            .ToArray();
        var max = NiceAxisMaximum(values.SelectMany(item => new[] { item.Item2, item.Item3 }).Max(), 5);
        var svg = SvgStart(700, 310);

        const double plotLeft = 72d;
        const double plotRight = 675d;
        const double plotTop = 24d;
        const double plotBottom = 245d;
        var plotHeight = plotBottom - plotTop;

        for (var tick = 0; tick <= 5; tick++)
        {
            var value = max * tick / 5;
            var y = plotBottom - plotHeight * tick / 5d;
            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8)}' y='{SvgNumber(y + 3)}' text-anchor='end' font-size='7'>{AxisValue(value)}</text>");
        }

        var groupWidth = (plotRight - plotLeft) / values.Length;
        var barWidth = Math.Min(88d, groupWidth * .36d);
        for (var index = 0; index < values.Length; index++)
        {
            var center = plotLeft + groupWidth * (index + .5d);
            var budgetHeight = (double)(values[index].Item2 / max) * plotHeight;
            var actualHeight = (double)(values[index].Item3 / max) * plotHeight;
            svg.Append($"<rect x='{SvgNumber(center - barWidth)}' y='{SvgNumber(plotBottom - budgetHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(budgetHeight)}' fill='{PurpleAccent}'/>");
            svg.Append($"<rect x='{SvgNumber(center)}' y='{SvgNumber(plotBottom - actualHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(actualHeight)}' fill='{Ink}'/>");
            svg.Append($"<text x='{SvgNumber(center - barWidth / 2d)}' y='{SvgNumber(plotBottom - budgetHeight - 6d)}' text-anchor='middle' font-size='8' font-weight='bold'>{Escape(WholeMoney(values[index].Item2))}</text>");
            svg.Append($"<text x='{SvgNumber(center + barWidth / 2d)}' y='{SvgNumber(plotBottom - actualHeight - 6d)}' text-anchor='middle' font-size='8' font-weight='bold'>{Escape(WholeMoney(values[index].Item3))}</text>");
            svg.Append($"<text x='{SvgNumber(center)}' y='{SvgNumber(plotBottom + 19d)}' text-anchor='middle' font-size='8'>{values[index].Item1}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='18' y='140' text-anchor='middle' font-size='8' transform='rotate(-90 18 140)'>Rand (R)</text>");
        svg.Append("<text x='580' y='14' font-size='8'>Budget</text><rect x='560' y='6' width='12' height='8' fill='#6D47FF'/><text x='640' y='14' font-size='8'>Actual</text><rect x='620' y='6' width='12' height='8' fill='#171717'/></svg>");
        return FinalizeSvg(svg);
    }

    private static string VarianceLabel(decimal variance) => variance > 0 ? $"{Money(variance)} above budget" : variance < 0 ? $"{Money(Math.Abs(variance))} below budget" : "On budget";

    private static void PageDefaults(
        PageDescriptor page,
        BudgetReportData report,
        string? reportLabel = null,
        bool transactionAppendix = false)
    {
        page.Size(PageSizes.A4);
        page.PageColor(Colors.White);
        page.MarginHorizontal(36);
        page.MarginVertical(24);
        page.DefaultTextStyle(style => style.FontSize(9).FontColor(Ink));

        page.Header().Column(column =>
        {
            column.Item().Height(28).Row(row =>
            {
                row.RelativeItem().AlignMiddle().Element(ZakaInsightsWordmark);
                row.ConstantItem(112).AlignMiddle().Element(KMLabsWordmark);
            });
            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Border);
            if (reportLabel != null) column.Item().PaddingTop(6).AlignRight().Text(reportLabel).FontSize(6).FontColor(Muted);
            if (transactionAppendix)
            {
                column.Item().ShowOnce().PaddingTop(26).Height(48).Column(heading =>
                {
                    heading.Item().Text("Transaction appendix").FontSize(20).Bold();
                    heading.Item().PaddingTop(7).Text("Transactions grouped by the category used in this report.").FontSize(9.5f);
                });
                column.Item().SkipOnce().PaddingTop(26).Height(48)
                    .Text("Transaction appendix - continued")
                    .FontSize(20)
                    .Bold();
            }
        });

        page.Footer().Column(column =>
        {
            column.Item().LineHorizontal(1).LineColor(Border);
            column.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem()
                    .Text($"Budget Report - {report.Budget.Month:MMMM yyyy}")
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken1);

                row.RelativeItem()
                    .AlignRight()
                    .DefaultTextStyle(style => style.FontSize(7).FontColor(Colors.Grey.Darken1))
                    .Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                    });
            });
        });
    }

    private static void ZakaInsightsWordmark(IContainer container)
    {
        container.Row(row =>
        {
            row.ConstantItem(28)
                .Height(28)
                .CornerRadius(5)
                .Image(ZakaInsightsIcon)
                .FitArea();
            row.ConstantItem(8);
            row.RelativeItem()
                .AlignMiddle()
                .Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(14.5f));
                    text.Span("Zaka").ExtraBold();
                    text.Span("Insights").SemiBold().FontColor(Green);
                });
        });
    }

    private static void KMLabsWordmark(IContainer container)
    {
        container.AlignRight().Row(row =>
        {
            row.ConstantItem(28)
                .Height(28)
                .Image(KMLabsBrandIcon)
                .FitArea();
        });
    }

    private static byte[] LoadEmbeddedResource(string resourceName)
    {
        using var resource = typeof(DocumentGenerationService).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The embedded document asset '{resourceName}' was not found.");
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static void SectionHeading(ColumnDescriptor column, string heading, string subtitle)
    {
        column.Item().PaddingTop(12).Text(heading).FontSize(20).Bold();
        column.Item().PaddingTop(7).PaddingBottom(9).Text(subtitle).FontSize(9.5f);
    }

    private static void MetricCard(
        IContainer container,
        string label,
        decimal value,
        string note,
        string background,
        string valueColor)
    {
        container
            .Height(84)
            .Background(Ink)
            .PaddingTop(2)
            .Element(card => card
                .Background(background)
                .Border(1)
                .BorderColor(Border)
                .Padding(9)
                .Column(column =>
                {
                    column.Item().Text(label).FontSize(8).Bold().FontColor(Colors.Grey.Darken1);
                    column.Item().PaddingTop(8).Text(Money(value)).FontSize(14).Bold().FontColor(valueColor);
                    column.Item().PaddingTop(9).Text(note).FontSize(7).FontColor(Colors.Grey.Darken1);
                }));
    }

    private static void BenefitMetricCard(
        IContainer container,
        string label,
        string value,
        string note,
        string valueColor)
    {
        container
            .Height(84)
            .Background(Ink)
            .PaddingTop(2)
            .Element(card => card
                .Background(Soft)
                .Border(1)
                .BorderColor(Border)
                .Padding(9)
                .Column(column =>
                {
                    column.Item().Text(label).FontSize(7.5f).Bold().FontColor(Muted);
                    column.Item().PaddingTop(8).Text(value).FontSize(13).Bold().FontColor(valueColor);
                    column.Item().PaddingTop(9).Text(note).FontSize(6.5f).FontColor(Muted);
                }));
    }

    private static void BenefitVehicleCard(IContainer container, PetrolCardVehicle vehicle)
    {
        container
            .Background(Soft)
            .Border(1)
            .BorderColor(Border)
            .CornerRadius(4)
            .Padding(12)
            .Column(column =>
            {
                column.Item().Text("VEHICLE INFORMATION").FontSize(8).Bold().FontColor(Muted);
                column.Item().PaddingTop(8).Text(vehicle.VehicleDescription).FontSize(14).Bold();
                column.Item().PaddingTop(10).Text($"Registration  {vehicle.RegistrationNumber}")
                    .FontSize(8)
                    .FontColor(Muted);
                column.Item().PaddingTop(12).Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        BenefitVehicleDetail(
                            left,
                            "Opening odometer",
                            $"{vehicle.OpeningOdometer.ToString("N0", CurrencyCulture)} km");
                        BenefitVehicleDetail(
                            left,
                            "Closing odometer",
                            $"{vehicle.ClosingOdometer.ToString("N0", CurrencyCulture)} km");
                        BenefitVehicleDetail(
                            left,
                            "Distance travelled",
                            $"{vehicle.DistanceTravelledKilometres.ToString("N0", CurrencyCulture)} km");
                    });
                    row.ConstantItem(36);
                    row.RelativeItem().Column(right =>
                    {
                        BenefitVehicleDetail(
                            right,
                            "Tank capacity",
                            $"{vehicle.TankCapacityLitres.ToString("0.0", CurrencyCulture)} L");
                        BenefitVehicleDetail(right, "Fuel type", vehicle.FuelType);
                    });
                });
            });
    }

    private static void BenefitVehicleDetail(ColumnDescriptor column, string label, string value)
    {
        column.Item().PaddingBottom(5).Row(row =>
        {
            row.RelativeItem().Text(label).FontSize(8).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(value).FontSize(8).Bold();
        });
    }

    private static void BenefitTransactionTable(
        IContainer container,
        BenefitsReportData benefit,
        CancellationToken ct)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(.95f);
                columns.RelativeColumn(2.55f);
                columns.RelativeColumn(.75f);
                columns.RelativeColumn(.8f);
                columns.RelativeColumn(.95f);
            });

            table.Header(header =>
            {
                BenefitTableHeader(header.Cell(), "Date");
                BenefitTableHeader(header.Cell(), "Description");
                BenefitTableHeader(header.Cell(), "Litres", true);
                BenefitTableHeader(header.Cell(), "Cost/L", true);
                BenefitTableHeader(header.Cell(), "Amount", true);
            });

            for (var index = 0; index < benefit.Transactions.Count; index++)
            {
                ct.ThrowIfCancellationRequested();
                var transaction = benefit.Transactions[index];
                var background = index % 2 == 0 ? "#FFFFFF" : Soft;
                DataCell(table.Cell(), transaction.TransactionDate.ToString("dd MMM yyyy"), background);
                DataCell(table.Cell(), transaction.Description, background);
                DataCell(table.Cell(), Litres(transaction.Litres), background, true);
                DataCell(table.Cell(), CostPerLitre(transaction.CostPerLitre), background, true);
                DataCell(table.Cell(), Money(transaction.TotalAmount), background, true);
            }

            BenefitTotalCell(table.Cell(), string.Empty);
            BenefitTotalCell(table.Cell(), "Total");
            BenefitTotalCell(table.Cell(), Litres(benefit.TotalLitres), true);
            BenefitTotalCell(table.Cell(), CostPerLitre(benefit.AverageCostPerLitre), true);
            BenefitTotalCell(table.Cell(), Money(benefit.StatementTotal), true);
        });
    }

    private static void BenefitTableHeader(IContainer container, string text, bool right = false)
    {
        var cell = container
            .Background(Ink)
            .PaddingHorizontal(7)
            .PaddingVertical(6);
        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);
        descriptor.FontSize(8).Bold().FontColor(Colors.White);
    }

    private static void BenefitTotalCell(IContainer container, string text, bool right = false)
    {
        var cell = container
            .Background(PurpleLight)
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(7)
            .PaddingVertical(5);
        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);
        descriptor.FontSize(8).Bold();
    }

    private static void TransactionCategoryHeader(IContainer container, BudgetReportCategory category)
    {
        container
            .Border(1)
            .BorderColor(category.StatusColor)
            .Background(category.StatusBackground)
            .Padding(8)
            .Row(row =>
            {
                row.RelativeItem(1.6f).Text(category.Name).FontSize(10.5f).Bold();
                row.RelativeItem().Text(category.StatusLabel).SemiBold().FontColor(category.StatusColor);
                row.RelativeItem().Text(
                    $"{(category.BudgetItem.IsMinimumAmount ? "Minimum" : "Maximum")}: {Money(category.BudgetAmount)}")
                    .FontSize(8)
                    .FontColor(Colors.Grey.Darken1);
                row.RelativeItem().Text($"Actual: {Money(category.Actual)}").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
    }

    private static void DarkHeader(IContainer container, string text)
    {
        container
            .Background(Ink)
            .PaddingHorizontal(7)
            .PaddingVertical(6)
            .Text(text)
            .FontSize(8)
            .Bold()
            .FontColor(Colors.White);
    }

    private static void ParentCategoryDataCell(
        IContainer container,
        string text,
        string background,
        bool right = false,
        string? color = null)
    {
        var cell = container
            .Background(background)
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(6)
            .PaddingVertical(4);

        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);

        descriptor.FontSize(7.5f).SemiBold();

        if (color != null)
            descriptor.FontColor(color);
    }

    private static void SubcategoryNameCell(IContainer container, string name)
    {
        container
            .Background(Colors.White)
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(6)
            .PaddingVertical(3)
            .Row(row =>
            {
                row.ConstantItem(17)
                    .Height(11)
                    .AlignMiddle()
                    .Svg("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 17 11'><path d='M3 0 V6 H15' fill='none' stroke='#6B6B76' stroke-width='1'/></svg>")
                    .FitArea();
                row.RelativeItem().Text(name).FontSize(7.5f);
            });
    }

    private static void IncomeMetricCard(
        IContainer container,
        string label,
        string value,
        string valueColor)
    {
        container
            .Height(78)
            .Background(Green)
            .PaddingTop(2)
            .Element(card => card
                .Background(Soft)
                .Border(.5f)
                .BorderColor(Border)
                .Padding(10)
                .Column(column =>
                {
                    column.Item().Text(label).FontSize(6.5f).FontColor(Muted);
                    column.Item().PaddingTop(16).Text(value).FontSize(13).Bold().FontColor(valueColor);
                }));
    }

    private static void IncomeTotalCell(IContainer container, string text)
    {
        container
            .Background(Soft)
            .Border(.5f)
            .BorderColor(Border)
            .Padding(8)
            .Text(text)
            .FontSize(8)
            .Bold();
    }

    private static void SalaryBreakdownTables(
        IContainer container,
        BudgetSalaryBreakdown salary,
        CancellationToken ct)
    {
        container.Column(column =>
        {
            column.Item().Element(section => SalaryBreakdownTable(
                section,
                "Cost to company",
                salary.CostToCompany,
                salary.CostToCompanyItems,
                "Cash earnings",
                salary.GrossPay,
                Red,
                ct));

            column.Item().PaddingTop(10).Element(section => SalaryBreakdownTable(
                section,
                "Earnings",
                null,
                salary.Earnings,
                "Gross salary",
                salary.GrossPay,
                Green,
                ct));

            column.Item().PaddingTop(10).Element(section => SalaryBreakdownTable(
                section,
                "Deductions",
                null,
                salary.Deductions,
                "Nett salary",
                salary.NettPay,
                Red,
                ct));
        });
    }

    private static void SalaryBreakdownTable(
        IContainer container,
        string title,
        decimal? titleAmount,
        IReadOnlyList<BudgetSalaryLineItem> items,
        string? resultLabel,
        decimal? resultAmount,
        string itemAmountColor,
        CancellationToken ct)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2f);
                columns.RelativeColumn(1.05f);
            });

            table.Header(header =>
            {
                header.Cell()
                    .ColumnSpan(2)
                    .Element(cell => SalarySectionTitle(cell, title, titleAmount));
                DarkHeader(header.Cell(), "Item");
                DarkHeader(header.Cell(), "Amount");
            });

            for (var index = 0; index < items.Count; index++)
            {
                ct.ThrowIfCancellationRequested();
                SalaryLineItemCell(table.Cell(), items[index].Name, false);
                SalaryLineItemAmountCell(
                    table.Cell(),
                    Money(items[index].Amount),
                    itemAmountColor,
                    false);
            }

            if (resultLabel != null && resultAmount.HasValue)
            {
                SalaryLineItemCell(table.Cell(), resultLabel, true);
                SalaryLineItemAmountCell(table.Cell(), Money(resultAmount.Value), Ink, true);
            }
        });
    }

    private static void SalarySectionTitle(
        IContainer container,
        string title,
        decimal? amount)
    {
        container
            .Background(Soft)
            .Border(.75f)
            .BorderColor(Border)
            .PaddingHorizontal(10)
            .PaddingVertical(6)
            .Row(row =>
            {
                row.RelativeItem().Text(title).FontSize(10.5f).Bold();
                if (amount.HasValue)
                    row.RelativeItem().AlignRight().Text(Money(amount.Value)).FontSize(10.5f).Bold();
            });
    }

    private static void SalaryLineItemCell(
        IContainer container,
        string text,
        bool bold)
    {
        var descriptor = container
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(10)
            .PaddingVertical(3)
            .Text(text)
            .FontSize(7.5f);

        if (bold)
            descriptor.Bold();
    }

    private static void SalaryLineItemAmountCell(
        IContainer container,
        string text,
        string color,
        bool bold)
    {
        var descriptor = container
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(10)
            .PaddingVertical(3)
            .Text(text)
            .FontSize(7.5f)
            .FontColor(color);

        if (bold)
            descriptor.Bold();
    }

    private static void InterpretationBox(IContainer container, string content)
    {
        container
            .Border(.75f)
            .BorderColor(Border)
            .PaddingHorizontal(12)
            .PaddingVertical(7)
            .Column(column =>
            {
                column.Item().Text("Interpretation").FontSize(10.5f).Bold();
                column.Item().PaddingTop(5).Text(content).FontSize(7.5f).LineHeight(1.2f);
            });
    }

    private static void CategoryDataCell(
        IContainer container,
        string text,
        string background,
        bool right = false,
        string? color = null)
    {
        var cell = container
            .Background(background)
            .Border(.5f)
            .BorderColor(Border)
            .PaddingHorizontal(6)
            .PaddingVertical(3);

        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);

        descriptor.FontSize(7.5f);

        if (color != null)
            descriptor.SemiBold().FontColor(color);
    }

    private static void DataCell(
        IContainer container,
        string text,
        string background,
        bool right = false,
        string? color = null)
    {
        var cell = container
            .Background(background)
            .Border(.5f)
            .BorderColor(Border)
            .Padding(6);

        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);

        if (color != null)
            descriptor.SemiBold().FontColor(color);
    }

    private static void TransactionTotalCell(IContainer container, string text, bool right = false)
    {
        var cell = container
            .Background(Soft)
            .Border(.5f)
            .BorderColor(Border)
            .Padding(6);

        var descriptor = right
            ? cell.AlignRight().Text(text)
            : cell.Text(text);

        descriptor.Bold();
    }

    private static IReadOnlyList<BudgetChartCategory> BuildChartCategories(BudgetReportData report)
    {
        var categories = report.Categories
            .Select(category => new BudgetChartCategory(
                category.Name,
                category.BudgetAmount,
                category.Actual))
            .ToList();

        if (categories.Count <= 12)
            return categories;

        var remainder = categories.Skip(11).ToList();
        return categories.Take(11)
            .Append(new BudgetChartCategory(
                "Other",
                remainder.Sum(category => category.Budget),
                remainder.Sum(category => category.Actual)))
            .ToList();
    }

    private static string BuildBudgetActualChart(BudgetReportData report)
    {
        const int width = 700;
        const int height = 350;
        const double plotLeft = 58;
        const double plotTop = 20;
        const double plotRight = 680;
        const double plotBottom = 248;

        var items = BuildChartCategories(report);
        var maxValue = items
            .SelectMany(item => new[] { item.Budget, item.Actual })
            .DefaultIfEmpty(1m)
            .Max();
        var tickCount = 5;
        var axisMaximum = NiceAxisMaximum(maxValue, tickCount);
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        var groupWidth = plotWidth / Math.Max(1, items.Count);
        var barWidth = Math.Max(4d, Math.Min(15d, groupWidth * .30d));
        var labelFontSize = items.Count <= 12 ? 8d : items.Count <= 16 ? 6.5d : 5.5d;

        var svg = SvgStart(width, height);
        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMaximum * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;

            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8)}' y='{SvgNumber(y + 3)}' text-anchor='end' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='145' text-anchor='middle' font-size='8' transform='rotate(-90 16 145)'>Rand</text>");

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var centerX = plotLeft + groupWidth * index + groupWidth / 2d;
            var budgetHeight = (double)(item.Budget / axisMaximum) * plotHeight;
            var actualHeight = (double)(item.Actual / axisMaximum) * plotHeight;
            var budgetX = centerX - barWidth - 1d;
            var actualX = centerX + 1d;

            svg.Append($"<rect x='{SvgNumber(budgetX)}' y='{SvgNumber(plotBottom - budgetHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(budgetHeight)}' fill='{PurpleAccent}'/>");
            svg.Append($"<rect x='{SvgNumber(actualX)}' y='{SvgNumber(plotBottom - actualHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(actualHeight)}' fill='{Ink}'/>");

            var labelX = centerX + 4d;
            var labelY = plotBottom + 18d;
            svg.Append($"<text x='{SvgNumber(labelX)}' y='{SvgNumber(labelY)}' text-anchor='end' font-size='{SvgNumber(labelFontSize)}' transform='rotate(-35 {SvgNumber(labelX)} {SvgNumber(labelY)})'>{Escape(item.Name)}</text>");
        }

        svg.Append("<rect x='565' y='7' width='10' height='7' fill='#6D47FF'/>");
        svg.Append("<text x='579' y='14' font-size='8'>Budget</text>");
        svg.Append("<rect x='625' y='7' width='10' height='7' fill='#171717'/>");
        svg.Append("<text x='639' y='14' font-size='8'>Actual</text>");
        svg.Append("</svg>");

        return FinalizeSvg(svg);
    }

    private static string BuildBudgetBreakdownChart(BudgetReportData report)
    {
        const int width = 700;
        const int height = 205;
        const double centerX = 125;
        const double centerY = 102;
        const double radius = 73;

        string[] colors =
        [
            PurpleAccent, Ink, "#009E73", "#0072B2", "#E69F00", "#CC79A7",
            "#D55E00", "#9AA0A6", "#00A6A6", "#56B4E9", "#F0B323", "#8C564B"
        ];

        var items = BuildChartCategories(report)
            .Where(category => category.Budget > 0m)
            .ToList();
        var total = items.Sum(category => category.Budget);

        var svg = SvgStart(width, height);

        if (items.Count == 0 || total <= 0m)
        {
            svg.Append("<text x='350' y='102' text-anchor='middle' font-size='9' fill='#6B6B76'>No category budgets were recorded.</text></svg>");
            return FinalizeSvg(svg);
        }

        var startAngle = -90d;
        var externalLabels = new List<(double Share, double Angle)>();
        for (var index = 0; index < items.Count; index++)
        {
            var share = (double)(items[index].Budget / total);
            var sweep = share * 360d;
            var endAngle = startAngle + sweep;
            var start = PolarPoint(centerX, centerY, radius, startAngle);
            var end = PolarPoint(centerX, centerY, radius, endAngle);
            var largeArc = sweep > 180d ? 1 : 0;
            var color = colors[index % colors.Length];

            svg.Append(
                $"<path d='M {SvgNumber(centerX)} {SvgNumber(centerY)} L {SvgNumber(start.X)} {SvgNumber(start.Y)} " +
                $"A {SvgNumber(radius)} {SvgNumber(radius)} 0 {largeArc} 1 {SvgNumber(end.X)} {SvgNumber(end.Y)} Z' " +
                $"fill='{color}' stroke='white' stroke-width='1'/>");

            var middleAngle = startAngle + sweep / 2d;
            if (share >= .045d)
            {
                var label = PolarPoint(centerX, centerY, radius * .62d, middleAngle);
                svg.Append($"<text x='{SvgNumber(label.X)}' y='{SvgNumber(label.Y + 3)}' text-anchor='middle' font-size='8' font-weight='bold' fill='white'>{share * 100d:0.0}%</text>");
            }
            else
            {
                externalLabels.Add((share, middleAngle));
            }

            startAngle = endAngle;
        }

        foreach (var right in new[] { false, true })
        {
            var labels = externalLabels
                .Where(label => Math.Cos(label.Angle * Math.PI / 180d) >= 0d == right)
                .OrderBy(label => PolarPoint(centerX, centerY, radius, label.Angle).Y)
                .ToList();

            const double labelGap = 13d;
            const double labelMargin = 10d;
            const double leaderOffset = 9d;
            var labelPositions = new double[labels.Count];

            for (var index = 0; index < labels.Count; index++)
            {
                var naturalPosition = PolarPoint(
                    centerX,
                    centerY,
                    radius + leaderOffset,
                    labels[index].Angle);
                labelPositions[index] = index == 0
                    ? Math.Max(labelMargin, naturalPosition.Y)
                    : Math.Max(naturalPosition.Y, labelPositions[index - 1] + labelGap);
            }

            if (labelPositions.Length > 0)
            {
                var overflow = labelPositions[^1] - (height - labelMargin);
                if (overflow > 0d)
                {
                    for (var index = 0; index < labelPositions.Length; index++)
                    {
                        labelPositions[index] -= overflow;
                    }
                }
            }

            for (var index = 0; index < labels.Count; index++)
            {
                var label = labels[index];
                var lineStart = PolarPoint(centerX, centerY, radius, label.Angle);
                var lineShoulder = PolarPoint(
                    centerX,
                    centerY,
                    radius + leaderOffset,
                    label.Angle);
                var elbowX = centerX + (right ? radius + 12d : -radius - 12d);
                var textX = right ? 220d : 42d;
                var y = labelPositions[index];
                svg.Append(
                    $"<path d='M {SvgNumber(lineStart.X)} {SvgNumber(lineStart.Y)} " +
                    $"L {SvgNumber(lineShoulder.X)} {SvgNumber(lineShoulder.Y)} " +
                    $"L {SvgNumber(elbowX)} {SvgNumber(y)} " +
                    $"L {SvgNumber(textX)} {SvgNumber(y)}' fill='none' stroke='#777' stroke-width='.7'/>");
                svg.Append($"<text x='{SvgNumber(textX + (right ? 2d : -2d))}' y='{SvgNumber(y + 3)}' text-anchor='{(right ? "start" : "end")}' font-size='7'>{label.Share * 100d:0.0}%</text>");
            }
        }

        for (var index = 0; index < items.Count; index++)
        {
            var column = index / 6;
            var row = index % 6;
            var x = 260 + column * 210;
            var y = 45 + row * 23;
            var color = colors[index % colors.Length];
            svg.Append($"<rect x='{x}' y='{y - 8}' width='11' height='11' fill='{color}'/>");
            svg.Append($"<text x='{x + 17}' y='{y}' font-size='9'>{Escape(items[index].Name)}</text>");
        }

        svg.Append("</svg>");

        return FinalizeSvg(svg);
    }

    private static (double X, double Y) PolarPoint(
        double centerX,
        double centerY,
        double radius,
        double angle)
    {
        var radians = angle * Math.PI / 180d;
        return (centerX + radius * Math.Cos(radians), centerY + radius * Math.Sin(radians));
    }

    private static string BuildSavingsAccountHealthChart(SavingsReportData savings)
    {
        const int width = 700;
        const int height = 230;
        const double plotLeft = 60d;
        const double plotTop = 15d;
        const double plotRight = 685d;
        const double plotBottom = 148d;
        const int tickCount = 5;

        var accounts = savings.Accounts
            .Select((account, colorIndex) => new { Account = account, ColorIndex = colorIndex })
            .ToList();
        var svg = SvgStart(width, height);

        if (accounts.Count == 0)
        {
            svg.Append("<text x='350' y='125' text-anchor='middle' font-size='10' fill='#6B6B76'>No savings account history was available for this period.</text></svg>");
            return FinalizeSvg(svg);
        }

        var balances = accounts
            .SelectMany(item => item.Account.MonthEndBalances)
            .ToList();
        var observedMaximum = balances.DefaultIfEmpty(0m).Max();
        var observedMinimum = balances.DefaultIfEmpty(0m).Min();
        var axisMaximum = NiceAxisMaximum(Math.Max(1m, observedMaximum) * 1.15m, tickCount);
        var axisMinimum = observedMinimum < 0m
            ? -NiceAxisMaximum(Math.Abs(observedMinimum), tickCount)
            : 0m;
        var axisRange = axisMaximum - axisMinimum;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        var pointSpacing = savings.Months.Count > 1
            ? plotWidth / (savings.Months.Count - 1)
            : 0d;

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMinimum + axisRange * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;
            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8d)}' y='{SvgNumber(y + 3d)}' text-anchor='end' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        for (var monthIndex = 0; monthIndex < savings.Months.Count; monthIndex++)
        {
            var x = savings.Months.Count == 1
                ? (plotLeft + plotRight) / 2d
                : plotLeft + monthIndex * pointSpacing;
            var label = savings.Months[monthIndex].ToString("MMM yyyy", CultureInfo.InvariantCulture);
            svg.Append($"<text x='{SvgNumber(x)}' y='{SvgNumber(plotBottom + 18d)}' text-anchor='middle' font-size='7'>{Escape(label)}</text>");
        }

        for (var accountIndex = 0; accountIndex < accounts.Count; accountIndex++)
        {
            var account = accounts[accountIndex].Account;
            var color = SavingsChartPalette[accounts[accountIndex].ColorIndex % SavingsChartPalette.Length];
            var points = account.MonthEndBalances
                .Select((balance, monthIndex) =>
                {
                    var x = savings.Months.Count == 1
                        ? (plotLeft + plotRight) / 2d
                        : plotLeft + monthIndex * pointSpacing;
                    var y = plotBottom - (double)((balance - axisMinimum) / axisRange) * plotHeight;
                    return (X: x, Y: y);
                })
                .ToList();
            var linePoints = string.Join(" ", points.Select(point => $"{SvgNumber(point.X)},{SvgNumber(point.Y)}"));

            svg.Append($"<polyline points='{linePoints}' fill='none' stroke='{color}' stroke-width='2.2'/>");
            foreach (var point in points)
            {
                svg.Append($"<circle cx='{SvgNumber(point.X)}' cy='{SvgNumber(point.Y)}' r='3.1' fill='{color}' stroke='white' stroke-width='1'/>");
            }
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='95' text-anchor='middle' font-size='8' transform='rotate(-90 16 95)'>Balance (R)</text>");

        var legendColumns = Math.Min(accounts.Count > 8 ? 6 : 4, accounts.Count);
        var legendColumnWidth = plotWidth / legendColumns;
        var legendRows = (int)Math.Ceiling((double)accounts.Count / legendColumns);
        var legendRowHeight = legendRows <= 2
            ? 20d
            : Math.Min(16d, 40d / (legendRows - 1));
        var legendLabelLength = legendColumns > 4 ? 16 : 24;
        for (var index = 0; index < accounts.Count; index++)
        {
            var column = index % legendColumns;
            var row = index / legendColumns;
            var x = plotLeft + column * legendColumnWidth;
            var y = 188d + row * legendRowHeight;
            var color = SavingsChartPalette[accounts[index].ColorIndex % SavingsChartPalette.Length];
            svg.Append($"<circle cx='{SvgNumber(x + 5d)}' cy='{SvgNumber(y - 3d)}' r='4.5' fill='{color}'/>");
            svg.Append($"<text x='{SvgNumber(x + 14d)}' y='{SvgNumber(y)}' font-size='7'>{Escape(CompactChartLabel(accounts[index].Account.Name, legendLabelLength))}</text>");
        }

        svg.Append("</svg>");
        return FinalizeSvg(svg);
    }

    private static string BuildOverallSavingsMovementChart(SavingsReportData savings)
    {
        const int width = 700;
        const int height = 135;
        const double plotLeft = 60d;
        const double plotTop = 14d;
        const double plotRight = 685d;
        const double plotBottom = 92d;
        const int tickCount = 3;

        var svg = SvgStart(width, height);
        if (savings.Accounts.Count == 0)
        {
            svg.Append("<text x='350' y='70' text-anchor='middle' font-size='10' fill='#6B6B76'>No savings account history was available for this period.</text></svg>");
            return FinalizeSvg(svg);
        }

        var balances = Enumerable.Range(0, savings.Months.Count)
            .Select(monthIndex => savings.Accounts.Sum(account => account.MonthEndBalances[monthIndex]))
            .ToList();
        var observedMaximum = balances.DefaultIfEmpty(0m).Max();
        var observedMinimum = balances.DefaultIfEmpty(0m).Min();
        var axisMaximum = NiceAxisMaximum(Math.Max(1m, observedMaximum) * 1.15m, tickCount);
        var axisMinimum = observedMinimum < 0m
            ? -NiceAxisMaximum(Math.Abs(observedMinimum), tickCount)
            : 0m;
        var axisRange = axisMaximum - axisMinimum;
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        var pointSpacing = savings.Months.Count > 1
            ? plotWidth / (savings.Months.Count - 1)
            : 0d;

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMinimum + axisRange * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;
            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8d)}' y='{SvgNumber(y + 3d)}' text-anchor='end' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        var points = balances
            .Select((balance, monthIndex) =>
            {
                var x = savings.Months.Count == 1
                    ? (plotLeft + plotRight) / 2d
                    : plotLeft + monthIndex * pointSpacing;
                var y = plotBottom - (double)((balance - axisMinimum) / axisRange) * plotHeight;
                return (X: x, Y: y, Balance: balance);
            })
            .ToList();
        var linePoints = string.Join(" ", points.Select(point => $"{SvgNumber(point.X)},{SvgNumber(point.Y)}"));
        svg.Append($"<polyline points='{linePoints}' fill='none' stroke='{PurpleAccent}' stroke-width='2.8'/>");

        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            var monthLabel = savings.Months[index].ToString("MMM yyyy", CultureInfo.InvariantCulture);
            var valueAnchor = index == 0
                ? "start"
                : index == points.Count - 1
                    ? "end"
                    : "middle";
            var valueX = index == 0
                ? point.X + 6d
                : index == points.Count - 1
                    ? point.X - 6d
                    : point.X;
            svg.Append($"<circle cx='{SvgNumber(point.X)}' cy='{SvgNumber(point.Y)}' r='3.8' fill='{PurpleAccent}' stroke='white' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(valueX)}' y='{SvgNumber(Math.Max(9d, point.Y - 8d))}' text-anchor='{valueAnchor}' font-size='7' font-weight='bold'>{Escape(Money(point.Balance))}</text>");
            svg.Append($"<text x='{SvgNumber(point.X)}' y='{SvgNumber(plotBottom + 18d)}' text-anchor='middle' font-size='7'>{Escape(monthLabel)}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='56' text-anchor='middle' font-size='8' transform='rotate(-90 16 56)'>Balance (R)</text>");
        svg.Append("</svg>");
        return FinalizeSvg(svg);
    }

    private static string BuildSavingsPositionChart(SavingsReportData savings)
    {
        const int width = 700;
        const int height = 200;
        const double plotLeft = 60d;
        const double plotTop = 18d;
        const double plotRight = 685d;
        const double plotBottom = 128d;
        const int tickCount = 4;

        var accounts = savings.Accounts.ToList();
        var svg = SvgStart(width, height);
        if (accounts.Count == 0)
        {
            svg.Append("<text x='350' y='105' text-anchor='middle' font-size='10' fill='#6B6B76'>No savings accounts were available.</text></svg>");
            return FinalizeSvg(svg);
        }

        var maximum = accounts.Select(account => Math.Max(0m, account.ReportBalance)).DefaultIfEmpty(1m).Max();
        var axisMaximum = NiceAxisMaximum(maximum, tickCount);
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        var groupWidth = plotWidth / accounts.Count;
        var barWidth = Math.Max(12d, Math.Min(58d, groupWidth * .68d));
        var labelFontSize = accounts.Count <= 6 ? 7.5d : accounts.Count <= 9 ? 6.5d : 5.8d;

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMaximum * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;
            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8d)}' y='{SvgNumber(y + 3d)}' text-anchor='end' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        for (var index = 0; index < accounts.Count; index++)
        {
            var account = accounts[index];
            var balance = Math.Max(0m, account.ReportBalance);
            var centerX = plotLeft + groupWidth * index + groupWidth / 2d;
            var barHeight = (double)(balance / axisMaximum) * plotHeight;
            var color = SavingsChartPalette[index % SavingsChartPalette.Length];
            svg.Append($"<rect x='{SvgNumber(centerX - barWidth / 2d)}' y='{SvgNumber(plotBottom - barHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(barHeight)}' fill='{color}'/>");
            svg.Append($"<text x='{SvgNumber(centerX)}' y='{SvgNumber(plotBottom - barHeight - 5d)}' text-anchor='middle' font-size='7' font-weight='bold'>{Escape(Money(account.ReportBalance))}</text>");

            var labelLines = SplitChartLabel(account.Name);
            for (var lineIndex = 0; lineIndex < labelLines.Count; lineIndex++)
            {
                svg.Append($"<text x='{SvgNumber(centerX)}' y='{SvgNumber(plotBottom + 17d + lineIndex * 10d)}' text-anchor='middle' font-size='{SvgNumber(labelFontSize)}'>{Escape(labelLines[lineIndex])}</text>");
            }
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='74' text-anchor='middle' font-size='8' transform='rotate(-90 16 74)'>Balance (R)</text>");
        svg.Append("</svg>");
        return FinalizeSvg(svg);
    }

    private static string BuildSavingsAllocationChart(SavingsProgressReportData progress)
    {
        const int width = 700;
        const int height = 230;
        const double centerX = 145d;
        const double centerY = 108d;
        const double radius = 78d;

        var goals = progress.Goals
            .Where(goal => goal.SavedAmount > 0m)
            .ToList();
        var total = goals.Sum(goal => goal.SavedAmount);
        var svg = SvgStart(width, height);

        if (goals.Count == 0 || total <= 0m)
        {
            svg.Append("<text x='350' y='112' text-anchor='middle' font-size='10' fill='#6B6B76'>No savings balance was allocated to goals for this report period.</text></svg>");
            return FinalizeSvg(svg);
        }

        var startAngle = -90d;
        for (var index = 0; index < goals.Count; index++)
        {
            var share = (double)(goals[index].SavedAmount / total);
            var sweep = share * 360d;
            var endAngle = startAngle + sweep;
            var start = PolarPoint(centerX, centerY, radius, startAngle);
            var end = PolarPoint(centerX, centerY, radius, endAngle);
            var largeArc = sweep > 180d ? 1 : 0;
            var color = SavingsChartPalette[index % SavingsChartPalette.Length];

            svg.Append(
                $"<path d='M {SvgNumber(centerX)} {SvgNumber(centerY)} L {SvgNumber(start.X)} {SvgNumber(start.Y)} " +
                $"A {SvgNumber(radius)} {SvgNumber(radius)} 0 {largeArc} 1 {SvgNumber(end.X)} {SvgNumber(end.Y)} Z' " +
                $"fill='{color}' stroke='white' stroke-width='1'/>");

            var middleAngle = startAngle + sweep / 2d;
            if (share >= .06d)
            {
                var label = PolarPoint(centerX, centerY, radius * .6d, middleAngle);
                svg.Append($"<text x='{SvgNumber(label.X)}' y='{SvgNumber(label.Y + 3d)}' text-anchor='middle' font-size='8' font-weight='bold' fill='white'>{share * 100d:0.0}%</text>");
            }

            startAngle = endAngle;
        }

        var legendColumns = goals.Count > 6 ? 2 : 1;
        var legendRows = (int)Math.Ceiling((double)goals.Count / legendColumns);
        var legendColumnWidth = 205d;
        var legendStartX = 275d;
        var legendStartY = 48d;
        var legendRowHeight = Math.Min(23d, 132d / Math.Max(1, legendRows));
        for (var index = 0; index < goals.Count; index++)
        {
            var column = index / legendRows;
            var row = index % legendRows;
            var x = legendStartX + column * legendColumnWidth;
            var y = legendStartY + row * legendRowHeight;
            var color = SavingsChartPalette[index % SavingsChartPalette.Length];
            svg.Append($"<rect x='{SvgNumber(x)}' y='{SvgNumber(y - 9d)}' width='11' height='11' fill='{color}'/>");
            svg.Append($"<text x='{SvgNumber(x + 17d)}' y='{SvgNumber(y)}' font-size='8'>{Escape(CompactChartLabel(goals[index].Name, 24))}</text>");
            svg.Append($"<text x='{SvgNumber(x + 17d)}' y='{SvgNumber(y + 10d)}' font-size='6.5' fill='{Muted}'>{Escape(Money(goals[index].SavedAmount))}</text>");
        }

        svg.Append("</svg>");
        return FinalizeSvg(svg);
    }

    private static string BuildBenefitsUsageChart(IReadOnlyList<BenefitsUsagePoint> usageTrend)
    {
        const int width = 700;
        const int height = 265;
        const double plotLeft = 48d;
        const double plotTop = 22d;
        const double plotRight = 685d;
        const double plotBottom = 220d;
        const int tickCount = 3;

        var svg = SvgStart(width, height);
        if (usageTrend.Count == 0)
        {
            svg.Append("<text x='350' y='132' text-anchor='middle' font-size='9' fill='#6B6B76'>No fuel usage was recorded for this period.</text></svg>");
            return FinalizeSvg(svg);
        }

        var maximum = NiceAxisMaximum(
            usageTrend.Select(item => item.Litres).DefaultIfEmpty(1m).Max(),
            tickCount);
        var plotHeight = plotBottom - plotTop;
        var groupWidth = (plotRight - plotLeft) / usageTrend.Count;
        var barWidth = Math.Min(44d, groupWidth * .45d);

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = maximum * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;
            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#D8D8E2' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8d)}' y='{SvgNumber(y + 3d)}' text-anchor='end' font-size='7' fill='{Muted}'>{Escape(AxisValue(value))}</text>");
        }

        for (var index = 0; index < usageTrend.Count; index++)
        {
            var item = usageTrend[index];
            var centerX = plotLeft + groupWidth * index + groupWidth / 2d;
            var barHeight = (double)(item.Litres / maximum) * plotHeight;
            var barTop = plotBottom - barHeight;
            var color = index == usageTrend.Count - 1 ? PurpleAccent : Purple;
            svg.Append($"<rect x='{SvgNumber(centerX - barWidth / 2d)}' y='{SvgNumber(barTop)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(barHeight)}' fill='{color}'/>");
            svg.Append($"<text x='{SvgNumber(centerX)}' y='{SvgNumber(barTop - 7d)}' text-anchor='middle' font-size='8' font-weight='bold'>{item.Litres.ToString("0.0", CurrencyCulture)} L</text>");
            svg.Append($"<text x='{SvgNumber(centerX)}' y='{SvgNumber(plotBottom + 18d)}' text-anchor='middle' font-size='7' fill='{Muted}'>{Escape(item.Month.ToString("MMM", CultureInfo.InvariantCulture))}</text>");
        }

        svg.Append("</svg>");
        return FinalizeSvg(svg);
    }

    private static IReadOnlyList<string> SplitChartLabel(string value)
    {
        var label = value.Trim();
        if (label.Length <= 18)
        {
            return [label];
        }

        var splitIndex = label.LastIndexOf(' ', Math.Min(18, label.Length - 1));
        if (splitIndex <= 0)
        {
            return [CompactChartLabel(label, 18)];
        }

        return
        [
            label[..splitIndex],
            CompactChartLabel(label[(splitIndex + 1)..], 18)
        ];
    }

    private static string CompactChartLabel(string value, int maximumLength)
    {
        var label = value.Trim();
        return label.Length <= maximumLength
            ? label
            : $"{label[..(maximumLength - 3)]}...";
    }

    private static string BuildDailyChart(IReadOnlyList<DailySpend> days)
    {
        const int width = 700;
        const int height = 340;
        const double plotLeft = 60;
        const double plotTop = 18;
        const double plotRight = 685;
        const double plotBottom = 255;

        var svg = SvgStart(width, height);
        if (days.Count == 0)
        {
            svg.Append("<text x='350' y='165' text-anchor='middle' font-size='10' fill='#6B6B76'>No daily spending was recorded.</text></svg>");
            return FinalizeSvg(svg);
        }

        var maxValue = days.Select(day => day.Amount).DefaultIfEmpty(1m).Max();
        var tickCount = 5;
        var axisMaximum = NiceAxisMaximum(maxValue, tickCount);
        var plotWidth = plotRight - plotLeft;
        var plotHeight = plotBottom - plotTop;
        var pointSpacing = plotWidth / Math.Max(1, days.Count - 1);

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMaximum * tick / tickCount;
            var y = plotBottom - plotHeight * tick / tickCount;

            svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(y)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(y)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(plotLeft - 8)}' y='{SvgNumber(y + 3)}' text-anchor='end' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        var coordinates = days
            .Select((day, index) => new
            {
                X = plotLeft + index * pointSpacing,
                Y = plotBottom - (double)(day.Amount / axisMaximum) * plotHeight
            })
            .ToList();

        var linePoints = string.Join(" ", coordinates.Select(point => $"{SvgNumber(point.X)},{SvgNumber(point.Y)}"));
        var areaPoints = $"{SvgNumber(coordinates[0].X)},{SvgNumber(plotBottom)} {linePoints} {SvgNumber(coordinates[^1].X)},{SvgNumber(plotBottom)}";

        svg.Append($"<polygon points='{areaPoints}' fill='#E9E2FF' fill-opacity='0.75'/>");
        svg.Append($"<polyline points='{linePoints}' fill='none' stroke='{PurpleAccent}' stroke-width='2.5'/>");

        foreach (var point in coordinates)
            svg.Append($"<circle cx='{SvgNumber(point.X)}' cy='{SvgNumber(point.Y)}' r='3.2' fill='{PurpleAccent}'/>");

        var tickIndexes = SelectTickIndexes(days.Count, 7);
        foreach (var index in tickIndexes)
        {
            var x = coordinates[index].X;
            var label = days[index].Date.ToString("dd MMM", CultureInfo.InvariantCulture);
            svg.Append($"<text x='{SvgNumber(x)}' y='{SvgNumber(plotBottom + 18)}' text-anchor='middle' font-size='7'>{Escape(label)}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='140' text-anchor='middle' font-size='8' transform='rotate(-90 16 140)'>Daily spend (R)</text>");
        svg.Append("</svg>");

        return FinalizeSvg(svg);
    }

    private static IReadOnlyList<int> SelectTickIndexes(int count, int maximumTicks)
    {
        if (count <= 0)
            return Array.Empty<int>();

        if (count <= maximumTicks)
            return Enumerable.Range(0, count).ToList();

        var indexes = new SortedSet<int> { 0, count - 1 };
        var interval = (count - 1d) / (maximumTicks - 1d);

        for (var tick = 1; tick < maximumTicks - 1; tick++)
            indexes.Add((int)Math.Round(tick * interval));

        return indexes.ToList();
    }

    private static decimal NiceAxisMaximum(decimal value, int intervals)
    {
        if (value <= 0m)
            return 1m;

        var safeIntervals = Math.Max(1, intervals);
        var rawStep = (double)value / safeIntervals;
        var magnitude = Math.Pow(10d, Math.Floor(Math.Log10(rawStep)));
        var normalized = rawStep / magnitude;
        var niceNormalized = normalized switch
        {
            <= 1d => 1d,
            <= 2d => 2d,
            <= 2.5d => 2.5d,
            <= 5d => 5d,
            _ => 10d
        };

        var step = niceNormalized * magnitude;
        return (decimal)(Math.Ceiling((double)value / step) * step);
    }

    private static string AxisValue(decimal value)
    {
        if (Math.Abs(value) >= 1_000_000m)
            return $"{value / 1_000_000m:0.#}M";

        return value.ToString("0", CultureInfo.InvariantCulture);
    }

    private static string Litres(decimal? value) =>
        value.HasValue
            ? $"{value.Value.ToString("0.0", CurrencyCulture)} L"
            : "-";

    private static string CostPerLitre(decimal? value) =>
        value.HasValue
            ? Money(value.Value)
            : "-";

    private static StringBuilder SvgStart(int width, int height)
    {
        return new StringBuilder(
            $"<svg xmlns='http://www.w3.org/2000/svg' " +
            $"viewBox='0 0 {width} {height}' " +
            $"preserveAspectRatio='xMidYMid meet' " +
            $"font-family='Lato' fill='{Ink}'>" +
            "<style>text { font-family: Lato, sans-serif; }</style>" +
            "<rect width='100%' height='100%' fill='white'/>");
    }

    private static string FinalizeSvg(StringBuilder svg)
    {
        svg.Replace("<text ", "<text font-family='Lato' ");
        return svg.ToString();
    }

    private static string SvgNumber(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Escape(string value) =>
        System.Security.SecurityElement.Escape(value) ?? string.Empty;

    private static string Money(decimal value) =>
        value.ToString("C", CurrencyCulture);

    private static string WholeMoney(decimal value) =>
        value.ToString("C0", CurrencyCulture);

    private static string SignedMoney(decimal value) =>
        value > 0m ? $"+{Money(value)}" : Money(value);

    private static string Percent(decimal value, decimal total) =>
        total <= 0m ? "0.0%" : $"{value / total * 100m:0.0}%";

    private static string PercentOfIncome(decimal value, decimal income) =>
        $"{Percent(value, income)} of income";

    private static string GetId(Budget budget) =>
        $"budget-{budget.Id}-{budget.Month:yyyy-MM}";

    private static string GetStorageKey(
        Budget budget,
        SpendingAnalysisPeriod spendingAnalysisPeriod,
        SavingsContributionPeriod savingsContributionPeriod,
        BudgetReportContentSettings reportContent) =>
        $"budget-document:v{BudgetDocumentStorageVersion}:{budget.Id}:{budget.Month:yyyy-MM}:spending-{spendingAnalysisPeriod}:savings-{savingsContributionPeriod}:income-{reportContent.IncludeIncomeBreakdown}:transactions-{reportContent.IncludeTransactionsBreakdown}:savings-content-{reportContent.IncludeSavingsBreakdown}:benefits-{reportContent.IncludeBenefits}:ai-insights-{reportContent.IncludeAiInsights}";

    private static int GetSpendingAnalysisPeriodCount(SpendingAnalysisPeriod period)
    {
        return period switch
        {
            SpendingAnalysisPeriod.PreviousMonth => 1,
            SpendingAnalysisPeriod.ThreeMonths => 3,
            SpendingAnalysisPeriod.SixMonths => 6,
            _ => throw new InvalidOperationException("Select a valid spending analysis period.")
        };
    }

    private static int GetSavingsContributionPeriodCount(SavingsContributionPeriod period)
    {
        return period switch
        {
            SavingsContributionPeriod.PreviousMonth => 1,
            SavingsContributionPeriod.ThreeMonths => 3,
            SavingsContributionPeriod.SixMonths => 6,
            _ => throw new InvalidOperationException("Select a valid savings contribution period.")
        };
    }

    private static GeneratedDocumentInfo ToInfo(Budget budget) =>
        new(
            GetId(budget),
            $"Budget | {budget.Month:MMMM yyyy}",
            $"{budget.PeriodStartDate:dd MMM yyyy} - {budget.PeriodEndDate:dd MMM yyyy}",
            $"ZakaInsights_Budget_Report_{budget.Month:MMMM_yyyy}.pdf",
            ContentType,
            budget.PeriodStartDate,
            budget.PeriodEndDate);

    private sealed class BenefitsReportData
    {
        public BenefitsReportData(
            decimal companyLimit,
            decimal statementTotal,
            PetrolCardVehicle vehicle,
            IReadOnlyList<PetrolCardTransaction> transactions,
            IReadOnlyList<BenefitsUsagePoint> usageTrend)
        {
            CompanyLimit = companyLimit;
            StatementTotal = statementTotal;
            Vehicle = vehicle;
            Transactions = transactions;
            UsageTrend = usageTrend;
        }

        public decimal CompanyLimit { get; }
        public decimal StatementTotal { get; }
        public decimal EmployeeContribution => Math.Max(StatementTotal - CompanyLimit, 0m);
        public decimal AvailableBenefit => Math.Max(CompanyLimit - StatementTotal, 0m);
        public PetrolCardVehicle Vehicle { get; }
        public IReadOnlyList<PetrolCardTransaction> Transactions { get; }
        public IReadOnlyList<BenefitsUsagePoint> UsageTrend { get; }
        public decimal TotalLitres => Transactions.Sum(item => item.Litres ?? 0m);
        public decimal? AverageCostPerLitre => TotalLitres > 0m
            ? Transactions
                .Where(item => item.Litres > 0m)
                .Sum(item => item.TotalAmount) / TotalLitres
            : null;
    }

    private sealed record BenefitsUsagePoint(DateTime Month, decimal Litres);

    private sealed class BudgetReportData
    {
        public BudgetReportData(
            Budget budget,
            IReadOnlyList<BudgetReportCategory> categories,
            IReadOnlyList<BudgetIncomeSource> incomeSources,
            BudgetSalaryBreakdown? salaryBreakdown,
            IReadOnlyList<BudgetPreviousPeriod> previousPeriods,
            SavingsReportData savings,
            SavingsProgressReportData savingsProgress,
            IReadOnlyList<BenefitsReportData> benefits,
            BudgetReportContentSettings reportContent,
            DateTime? reportThrough)
        {
            Budget = budget;
            Categories = categories;
            IncomeSources = incomeSources;
            SalaryBreakdown = salaryBreakdown;
            PreviousPeriods = previousPeriods;
            Savings = savings;
            SavingsProgress = savingsProgress;
            Benefits = benefits;
            ReportContent = reportContent;
            ReportThrough = reportThrough ?? budget.PeriodEndDate.Date;
            IsInterim = reportThrough.HasValue;
            DailySpend = BuildDailySpend(budget, categories, ReportThrough);
            DailySpendRows = DailySpend.Where(item => item.Amount != 0m).ToList();
        }

        public Budget Budget { get; }
        public IReadOnlyList<BudgetReportCategory> Categories { get; }
        public IReadOnlyList<DailySpend> DailySpend { get; }
        public IReadOnlyList<DailySpend> DailySpendRows { get; }
        public IReadOnlyList<BudgetPreviousPeriod> PreviousPeriods { get; }
        public IReadOnlyList<BudgetIncomeSource> IncomeSources { get; }
        public BudgetSalaryBreakdown? SalaryBreakdown { get; }
        public SavingsReportData Savings { get; }
        public SavingsProgressReportData SavingsProgress { get; }
        public IReadOnlyList<BenefitsReportData> Benefits { get; }
        public BudgetReportContentSettings ReportContent { get; }
        public DateTime ReportThrough { get; }
        public bool IsInterim { get; }
        public decimal Income => IncomeSources.Sum(source => source.Amount);
        public decimal LargestIncomeSourceAmount => IncomeSources.Count == 0
            ? 0m
            : IncomeSources.Max(source => source.Amount);
        public decimal TotalBudget => Categories.Sum(item => item.BudgetAmount);
        public decimal TotalSpend => Categories.Sum(item => item.Actual);
        public decimal CashRemaining => Income - TotalSpend;
        public decimal Variance => TotalSpend - TotalBudget;
        public string SpendingAnalysisDescription => PreviousPeriods.Count switch
        {
            0 => "Current budget performance.",
            1 => "Current budget performance compared with the previous month.",
            _ => $"Current budget performance compared with the previous {PreviousPeriods.Count} months."
        };

        public IReadOnlyList<BudgetReportCategory> Overspent => Categories
            .Where(item => item.Status == BudgetStatus.Overspent)
            .OrderByDescending(item => item.Variance)
            .ToList();

        public IReadOnlyList<BudgetReportCategory> Underspent => Categories
            .Where(item => item.Status == BudgetStatus.Underspent)
            .OrderByDescending(item => Math.Abs(item.Variance))
            .ToList();

        public IReadOnlyList<BudgetReportCategory> TargetsNotMet => Categories
            .Where(item => item.Status == BudgetStatus.TargetNotMet)
            .OrderByDescending(item => Math.Abs(item.Variance))
            .ToList();

        public IReadOnlyList<BudgetReportCategory> OnBudget => Categories
            .Where(item => item.Status is BudgetStatus.OnBudget or BudgetStatus.TargetMet)
            .ToList();

        public IReadOnlyList<BudgetReportCategory> TransactionCategories => Categories
            .Where(item => item.Status == BudgetStatus.Overspent && item.Transactions.Count > 0)
            .Concat(Categories.Where(item => item.Status == BudgetStatus.OnBudget && item.Transactions.Count > 0))
            .Concat(Categories.Where(item => item.Status == BudgetStatus.TargetMet && item.Transactions.Count > 0))
            .Concat(Categories.Where(item => item.Status == BudgetStatus.TargetNotMet && item.Transactions.Count > 0))
            .Concat(Categories.Where(item => item.Status == BudgetStatus.Underspent && item.Transactions.Count > 0))
            .Concat(Categories.Where(item => item.Status == BudgetStatus.NotBudgeted && item.Transactions.Count > 0))
            .ToList();

        public decimal TotalOverspend => Overspent.Sum(item => item.Variance);
        public decimal TotalUnderspend => Underspent.Sum(item => Math.Abs(item.Variance));
        public int TransactionCount => Categories.Sum(item => item.Transactions.Count);
        public string ResultHeadline => Variance > 0m ? "Over budget" : Variance < 0m ? "Under budget" : "On budget";

        public string ResultDetail => Variance > 0m
            ? $"{Money(Variance)} above category budgets"
            : Variance < 0m
                ? $"{Money(Math.Abs(Variance))} below category budgets"
                : "Spending matched category budgets";

        public string OverallNarrative => Variance > 0m
            ? $"Actual spending was {Money(TotalSpend)} against total category budgets of {Money(TotalBudget)}. The period finished {Money(Variance)} above the combined category budget."
            : Variance < 0m
                ? $"Actual spending was {Money(TotalSpend)} against total category budgets of {Money(TotalBudget)}. The period finished {Money(Math.Abs(Variance))} below the combined category budget."
                : $"Actual spending was {Money(TotalSpend)} and matched the total category budget of {Money(TotalBudget)}.";

        public string LargestCategoryNarrative
        {
            get
            {
                if (Categories.Count == 0)
                    return "No category spending was recorded.";

                var category = Categories.MaxBy(item => item.Actual)!;
                return $"{category.Name} recorded the highest spend at {Money(category.Actual)}, representing {Percent(category.Actual, TotalSpend)} of total spending.";
            }
        }

        public string LargestOverspendNarrative => Overspent.Count == 0
            ? "No category exceeded its budget."
            : $"{Overspent[0].Name} exceeded budget by {Money(Overspent[0].Variance)} and contributed {Percent(Overspent[0].Variance, TotalOverspend)} of total overspending.";

        public IReadOnlyList<string> Findings
        {
            get
            {
                var findings = new List<string>();

                if (Overspent.Count > 0)
                {
                    findings.Add($"{Overspent[0].Name} was the largest overspend at {Money(Overspent[0].Variance)}.");
                    findings.Add($"The three largest overspent categories contributed {Percent(Overspent.Take(3).Sum(item => item.Variance), TotalOverspend)} of total overspending.");
                }
                else
                {
                    findings.Add("No category exceeded its budget.");
                }

                if (TargetsNotMet.Count > 0)
                {
                    findings.Add($"{TargetsNotMet[0].Name} had the largest minimum-target shortfall at {Money(Math.Abs(TargetsNotMet[0].Variance))}.");
                }

                if (Categories.Count > 0)
                {
                    var largest = Categories.MaxBy(item => item.Actual)!;
                    findings.Add($"{largest.Name} represented {Percent(largest.Actual, TotalSpend)} of total spending.");
                }
                else
                {
                    findings.Add("No category spending was recorded.");
                }

                findings.Add($"{Categories.Count(item => !item.BudgetItem.IsMinimumAmount && item.Usage >= 110m)} maximum budget items used at least 110% of their limits.");
                findings.Add($"{TargetsNotMet.Count} minimum budget items did not meet their targets.");

                return findings;
            }
        }

        public IReadOnlyList<(string Title, string Result)> CalculatedFindings =>
        [
            ("Largest overspend", Overspent.Count == 0 ? "None" : $"{Overspent[0].Name}: {Money(Overspent[0].Variance)}"),
            ("Largest target shortfall", TargetsNotMet.Count == 0 ? "None" : $"{TargetsNotMet[0].Name}: {Money(Math.Abs(TargetsNotMet[0].Variance))}"),
            ("Top three overspends", $"{Percent(Overspent.Take(3).Sum(item => item.Variance), TotalOverspend)} of all overspending"),
            ("Largest spending category", Categories.Count == 0 ? "None" : $"{Categories.MaxBy(item => item.Actual)!.Name}: {Percent(Categories.Max(item => item.Actual), TotalSpend)} of total spend"),
            ("Maximum items using at least 110%", Categories.Count(item => !item.BudgetItem.IsMinimumAmount && item.Usage >= 110m).ToString()),
            ("Minimum targets not met", TargetsNotMet.Count.ToString())
        ];

        public BudgetAnalysisInput ToAnalysisInput()
        {
            var transactions = Categories.SelectMany(category => category.Transactions).ToList();
            var previousPeriods = PreviousPeriods
                .Select(previousPeriod => new BudgetAnalysisPreviousPeriod(
                    previousPeriod.Month.ToString("MMMM yyyy"),
                    Money(previousPeriod.TotalBudget),
                    Money(previousPeriod.TotalSpend),
                    VarianceLabel(previousPeriod.Variance),
                    SignedMoney(TotalSpend - previousPeriod.TotalSpend),
                    PercentageMovement(TotalSpend, previousPeriod.TotalSpend),
                    SignedMoney(Variance - previousPeriod.Variance),
                    OverspendMovement(Variance, previousPeriod.Variance)))
                .ToList();
            var periodSegments = BuildPeriodSegments(transactions);
            var allRepeatedSpendingGroups = transactions
                .Where(item => !string.IsNullOrWhiteSpace(item.Description))
                .GroupBy(item => new { item.Description, item.Category })
                .Where(group => group.Count() >= 2)
                .OrderByDescending(group => group.Sum(item => item.Amount))
                .ToList();
            var repeatedSpendingGroups = allRepeatedSpendingGroups
                .Take(12)
                .Select(group => new BudgetAnalysisSpendingGroup(
                    group.Key.Description,
                    group.Key.Category,
                    Money(group.Sum(item => item.Amount)),
                    Percent(group.Sum(item => item.Amount), TotalSpend),
                    group.Count(),
                    Money(group.Average(item => item.Amount)),
                    Money(group.Max(item => item.Amount))))
                .ToList();
            var savingsGoals = SavingsProgress.Goals
                .Select(goal => new BudgetAnalysisSavingsGoal(
                    goal.Name,
                    Money(goal.TargetAmount),
                    Money(goal.SavedAmount),
                    Money(Math.Max(goal.TargetAmount - goal.SavedAmount, 0m)),
                    $"{goal.ProgressPercentage:0.0}%"))
                .ToList();

            return new BudgetAnalysisInput(
                $"{Budget.PeriodStartDate:dd MMMM yyyy} - {ReportThrough:dd MMMM yyyy}",
                Money(Income),
                Money(TotalBudget),
                Money(TotalSpend),
                VarianceLabel(Variance),
                Money(CashRemaining),
                Percent(CashRemaining, Income),
                previousPeriods,
                Categories.Select(category => new BudgetAnalysisCategory(
                    category.Name,
                    Money(category.BudgetAmount),
                    category.IsUnallocatedSpend ? "Not budgeted" : category.BudgetItem.IsMinimumAmount ? "Minimum" : "Maximum",
                    category.StatusLabel,
                    Money(category.Actual),
                    category.IsUnallocatedSpend ? "Not budgeted" : VarianceLabel(category.Variance),
                    category.UsageLabel,
                    Percent(category.Actual, TotalSpend),
                    category.Transactions.Count,
                    category.Transactions.OrderByDescending(item => item.Amount).Take(3)
                        .Select(item => new BudgetAnalysisTransaction(
                            item.Description,
                            Money(item.Amount),
                            item.Date.ToString("dd MMMM yyyy"))).ToList(),
                    category.Transactions
                        .Where(item => !string.IsNullOrWhiteSpace(GetTransactionBreakdownName(item)) &&
                            !string.Equals(
                                GetTransactionBreakdownName(item),
                                category.Name,
                                StringComparison.OrdinalIgnoreCase))
                        .GroupBy(GetTransactionBreakdownName, StringComparer.OrdinalIgnoreCase)
                        .OrderByDescending(group => group.Sum(item => item.Amount))
                        .Select(group => new BudgetAnalysisSubcategory(
                            group.Key,
                            Money(group.Sum(item => item.Amount)),
                            Percent(group.Sum(item => item.Amount), category.Actual),
                            group.Count()))
                        .ToList())).ToList(),
                DailySpendRows.OrderByDescending(item => item.Amount).Take(6)
                    .Select(item => new BudgetAnalysisDailySpend(
                        item.Date.ToString("dd MMMM yyyy"),
                        Money(item.Amount),
                        Percent(item.Amount, TotalSpend))).ToList(),
                periodSegments,
                repeatedSpendingGroups,
                savingsGoals,
                ReportContent.IncludeSavingsBreakdown,
                TransactionCount);
        }

        private IReadOnlyList<BudgetAnalysisPeriodSegment> BuildPeriodSegments(
            IReadOnlyList<BudgetTransaction> transactions)
        {
            var start = Budget.PeriodStartDate.Date;
            var end = ReportThrough.Date;
            var firstEnd = start.AddDays(6) < end ? start.AddDays(6) : end;
            var lastStart = end.AddDays(-6) > firstEnd ? end.AddDays(-6) : firstEnd.AddDays(1);

            return
            [
                PeriodSegment("First 7 days", start, firstEnd, transactions),
                PeriodSegment("Middle of period", firstEnd.AddDays(1), lastStart.AddDays(-1), transactions),
                PeriodSegment("Last 7 days", lastStart, end, transactions)
            ];
        }

        private BudgetAnalysisPeriodSegment PeriodSegment(
            string label,
            DateTime start,
            DateTime end,
            IReadOnlyList<BudgetTransaction> transactions)
        {
            IReadOnlyList<BudgetTransaction> segment = start > end
                ? Array.Empty<BudgetTransaction>()
                : transactions.Where(item => item.Date.Date >= start && item.Date.Date <= end).ToList();
            var amount = segment.Sum(item => item.Amount);
            return new BudgetAnalysisPeriodSegment(label, Money(amount), Percent(amount, TotalSpend), segment.Count);
        }

        private static string PercentageMovement(decimal current, decimal previous)
        {
            if (previous == 0m)
                return "Not comparable because the previous value was zero";

            var change = (current - previous) / Math.Abs(previous) * 100m;
            return change > 0m ? $"{change:0.0}% increase" : change < 0m ? $"{Math.Abs(change):0.0}% decrease" : "No change";
        }

        private static string OverspendMovement(decimal currentVariance, decimal previousVariance)
        {
            if (previousVariance <= 0m)
                return currentVariance > 0m ? "Moved from not overspent to overspent" : "Neither period was overspent";
            if (currentVariance <= 0m)
                return "Previous-period overspending was fully eliminated";

            var reduction = (previousVariance - currentVariance) / previousVariance * 100m;
            return reduction >= 0m ? $"Overspending reduced by {reduction:0.0}%" : $"Overspending increased by {Math.Abs(reduction):0.0}%";
        }

        private static IReadOnlyList<DailySpend> BuildDailySpend(
            Budget budget,
            IReadOnlyList<BudgetReportCategory> categories,
            DateTime reportThrough)
        {
            var totals = categories
                .SelectMany(item => item.Transactions)
                .GroupBy(item => item.Date.Date)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

            var start = budget.PeriodStartDate.Date;
            var end = reportThrough.Date;

            if (end < start)
                (start, end) = (end, start);

            var result = new List<DailySpend>();
            for (var date = start; date <= end; date = date.AddDays(1))
                result.Add(new DailySpend(date, totals.GetValueOrDefault(date)));

            return result;
        }
    }

    private sealed record SavingsReportData(
        IReadOnlyList<DateTime> Months,
        IReadOnlyList<SavingsReportAccount> Accounts)
    {
        public DateTime AsOfMonth => Months[^1];

        public decimal TotalBalance => Accounts.Sum(account => account.ReportBalance);

        public string PeriodDescription => Months.Count == 1
            ? "the previous month"
            : $"the previous {Months.Count} months";
    }

    private sealed record SavingsReportAccount(
        string AccountNumber,
        string Name,
        decimal ReportBalance,
        IReadOnlyList<decimal> MonthEndBalances);

    private sealed record SavingsProgressReportData(
        DateTime AsOfMonth,
        IReadOnlyList<SavingsProgressGoal> Goals)
    {
        public decimal TotalTarget => Goals.Sum(goal => goal.TargetAmount);

        public decimal TotalSaved => Goals.Sum(goal => goal.SavedAmount);
    }

    private sealed record SavingsProgressGoal(
        string Name,
        decimal TargetAmount,
        decimal SavedAmount)
    {
        public decimal ProgressPercentage => TargetAmount <= 0m
            ? 0m
            : SavedAmount / TargetAmount * 100m;
    }

    private sealed record BudgetIncomeSource(string Name, decimal Amount);

    /// <summary>
    /// Represents the payslip values rendered in the salary breakdown section.
    /// </summary>
    /// <param name="CostToCompany">The payslip cost-to-company value.</param>
    /// <param name="GrossPay">The payslip gross-pay value.</param>
    /// <param name="NettPay">The payslip nett-pay value.</param>
    /// <param name="CostToCompanyItems">The payslip cost-to-company line items.</param>
    /// <param name="Earnings">The payslip earnings line items.</param>
    /// <param name="Deductions">The payslip deduction line items.</param>
    private sealed record BudgetSalaryBreakdown(
        decimal CostToCompany,
        decimal GrossPay,
        decimal NettPay,
        IReadOnlyList<BudgetSalaryLineItem> CostToCompanyItems,
        IReadOnlyList<BudgetSalaryLineItem> Earnings,
        IReadOnlyList<BudgetSalaryLineItem> Deductions);

    /// <summary>
    /// Represents a payslip line item rendered in the salary breakdown section.
    /// </summary>
    /// <param name="Name">The customer-facing line-item name.</param>
    /// <param name="Amount">The payslip line-item amount.</param>
    private sealed record BudgetSalaryLineItem(string Name, decimal Amount);

    private sealed record BudgetChartCategory(string Name, decimal Budget, decimal Actual);

    private sealed class BudgetReportCategory
    {
        public BudgetReportCategory(BudgetItem budget, IReadOnlyList<BudgetTransaction> transactions)
        {
            BudgetItem = budget;
            Transactions = transactions;
        }

        public BudgetItem BudgetItem { get; }
        public IReadOnlyList<BudgetTransaction> Transactions { get; }
        public string Name => BudgetItem.Name;
        public bool IsUnallocatedSpend => BudgetItem.IsSystemGenerated &&
            (string.Equals(BudgetItem.Name, UnallocatedSystemBudgetName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(BudgetItem.Name, LegacyUnallocatedSystemBudgetName, StringComparison.OrdinalIgnoreCase));
        public decimal BudgetAmount => IsUnallocatedSpend ? 0m : BudgetItem.Amount;
        public decimal Actual => Transactions.Sum(item => item.Amount);
        public decimal Variance => Actual - BudgetAmount;
        public decimal Usage => BudgetAmount <= 0m ? Actual > 0m ? 100m : 0m : Actual / BudgetAmount * 100m;
        public BudgetStatus Status => IsUnallocatedSpend
            ? BudgetStatus.NotBudgeted
            : BudgetItem.IsMinimumAmount
            ? Actual >= BudgetAmount ? BudgetStatus.TargetMet : BudgetStatus.TargetNotMet
            : Actual > BudgetAmount ? BudgetStatus.Overspent : Actual == BudgetAmount ? BudgetStatus.OnBudget : BudgetStatus.Underspent;
        public string BudgetLabel => IsUnallocatedSpend ? "-" : Money(BudgetAmount);
        public string VarianceLabel => IsUnallocatedSpend ? "-" : Money(Variance);
        public string UsageLabel => IsUnallocatedSpend ? "-" : $"{Usage:0.0}%";
        public string StatusLabel => Status switch
        {
            BudgetStatus.Overspent => "Overspent",
            BudgetStatus.OnBudget => "On budget",
            BudgetStatus.TargetMet => "Target met",
            BudgetStatus.TargetNotMet => "Target not met",
            BudgetStatus.NotBudgeted => "Not budgeted",
            _ => "Underspent"
        };

        public string StatusColor => Status switch
        {
            BudgetStatus.Overspent => Red,
            BudgetStatus.TargetNotMet => Red,
            BudgetStatus.TargetMet => Green,
            BudgetStatus.OnBudget => Muted,
            BudgetStatus.NotBudgeted => Muted,
            _ => Green
        };

        public string StatusBackground => Status switch
        {
            BudgetStatus.Overspent => RedLight,
            BudgetStatus.TargetNotMet => RedLight,
            BudgetStatus.TargetMet => GreenLight,
            BudgetStatus.OnBudget => "#F3F3F6",
            BudgetStatus.NotBudgeted => "#F3F3F6",
            _ => GreenLight
        };

        public string AllocationLabel(decimal income) => IsUnallocatedSpend ? "-" : Percent(BudgetAmount, income);
    }

    private sealed record DailySpend(DateTime Date, decimal Amount);
    private sealed record BudgetPreviousPeriod(DateTime Month, decimal TotalBudget, decimal TotalSpend, decimal Variance);

    private enum BudgetStatus
    {
        Overspent,
        OnBudget,
        TargetMet,
        TargetNotMet,
        Underspent,
        NotBudgeted
    }
}
