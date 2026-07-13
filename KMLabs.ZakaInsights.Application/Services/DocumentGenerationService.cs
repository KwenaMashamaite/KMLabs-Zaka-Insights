using System.Globalization;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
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

    private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");
    private static readonly string[] ChartColors =
    {
        "#247DB3", "#FF7F0E", "#2CA02C", "#D62728",
        "#9467BD", "#8C564B", "#E377C2", "#7F7F7F",
        "#BCBD22", "#17BECF", "#4C78A8", "#F58518",
        "#54A24B", "#E45756", "#B279A2", "#FF9DA6"
    };

    private readonly IBudgetService _budgetService;
    private readonly IUserSettingsService _userSettingsService;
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
    /// <param name="userSettingsService">The service that provides document protection settings.</param>
    /// <param name="budgetAnalysisAgent">The focused agent that produces Advanced report narratives.</param>
    /// <param name="featureAvailability">The service that controls optional report capabilities.</param>
    public DocumentGenerationService(
        IBudgetService budgetService,
        IUserSettingsService userSettingsService,
        IBudgetAnalysisAgent budgetAnalysisAgent,
        IFeatureAvailabilityService featureAvailability)
    {
        _budgetService = budgetService;
        _userSettingsService = userSettingsService;
        _budgetAnalysisAgent = budgetAnalysisAgent;
        _featureAvailability = featureAvailability;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GeneratedDocumentInfo>> GetAvailableDocumentsAsync(CancellationToken ct = default)
    {
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var salaries = await _budgetService.GetSalariesAsync(ct);

        return salaries
            .Where(item => item.Month.Date < currentMonth)
            .OrderByDescending(item => item.Month)
            .Select(ToInfo)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GeneratedDocumentInfo>> GetDeliverableDocumentsAsync(
        CancellationToken ct = default)
    {
        var salaries = await _budgetService.GetSalariesAsync(ct);

        return salaries
            .Where(item => item.PeriodEndDate.Date < DateTime.Today)
            .OrderByDescending(item => item.PeriodEndDate)
            .Select(ToInfo)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<GeneratedDocument> GenerateAsync(
        string documentId,
        BudgetReportType reportType = BudgetReportType.Standard,
        CancellationToken ct = default)
    {
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return await GenerateAsync(
            documentId,
            salary => salary.Month.Date < currentMonth,
            reportType,
            ct);
    }

    /// <inheritdoc />
    public Task<GeneratedDocument> GenerateDeliverableAsync(
        string documentId,
        BudgetReportType reportType = BudgetReportType.Standard,
        CancellationToken ct = default)
    {
        return GenerateAsync(
            documentId,
            salary => salary.PeriodEndDate.Date < DateTime.Today,
            reportType,
            ct);
    }

    private async Task<GeneratedDocument> GenerateAsync(
        string documentId,
        Func<BudgetSalary, bool> isEligible,
        BudgetReportType reportType,
        CancellationToken ct)
    {
        if (reportType == BudgetReportType.Advanced &&
            !await _featureAvailability.IsEnabledAsync(FeatureNames.AdvancedBudgetReports, ct))
        {
            throw new InvalidOperationException("Advanced budget reports are not currently available.");
        }

        var password = await _userSettingsService.GetDocumentPasswordAsync(ct)
            ?? throw new InvalidOperationException(
                "Set a document password in Settings before viewing documents.");
        var salaries = await _budgetService.GetSalariesAsync(ct);
        var salary = salaries.FirstOrDefault(item =>
                GetId(item) == documentId &&
                isEligible(item))
            ?? throw new KeyNotFoundException("The requested document was not found.");

        var allBudgets = await _budgetService.GetBudgetsAsync(ct);
        var budgets = allBudgets
            .Where(item => item.SalaryId == salary.Id && item.SalaryMonth == salary.Month && !item.IsComponent)
            .OrderByDescending(item => item.Amount)
            .ToList();

        var categories = new List<BudgetReportCategory>(budgets.Count);

        foreach (var budget in budgets)
        {
            ct.ThrowIfCancellationRequested();

            var transactions = await _budgetService.GetBudgetTransactionsAsync(budget.Id, ct);
            var expenses = transactions
                .Where(item => !item.IsMoneyIn)
                .OrderBy(item => item.Date)
                .ToList();

            categories.Add(new BudgetReportCategory(budget, expenses));
        }

        var previousPeriod = await BuildPreviousPeriodAsync(salary, salaries, allBudgets, ct);
        var report = new BudgetReportData(salary, categories, previousPeriod);
        BudgetAnalysisInsight? analysis = null;
        if (reportType == BudgetReportType.Advanced)
            analysis = await _budgetAnalysisAgent.AnalyzeAsync(report.ToAnalysisInput(), ct);
        var info = ToInfo(salary);

        ct.ThrowIfCancellationRequested();
        var unprotectedContent = Document.Create(container => Compose(container, report, reportType, analysis, ct)).GeneratePdf();
        ct.ThrowIfCancellationRequested();
        var content = ProtectDocument(unprotectedContent, password, ct);

        var fileName = $"ZakaInsights_Budget_Insight_{reportType}_{salary.Month:MMMM_yyyy}.pdf";
        return new GeneratedDocument(fileName, ContentType, content);
    }

    private async Task<BudgetPreviousPeriod?> BuildPreviousPeriodAsync(
        BudgetSalary salary,
        IReadOnlyList<BudgetSalary> salaries,
        IReadOnlyList<Budget> allBudgets,
        CancellationToken ct)
    {
        var previousSalary = salaries
            .Where(item => item.PeriodEndDate < salary.PeriodStartDate)
            .OrderByDescending(item => item.PeriodEndDate)
            .FirstOrDefault();
        if (previousSalary == null)
            return null;

        var previousBudgets = allBudgets
            .Where(item => item.SalaryId == previousSalary.Id &&
                item.SalaryMonth == previousSalary.Month &&
                !item.IsComponent)
            .ToList();
        var totalSpend = 0m;
        foreach (var budget in previousBudgets)
        {
            ct.ThrowIfCancellationRequested();
            totalSpend += (await _budgetService.GetBudgetTransactionsAsync(budget.Id, ct))
                .Where(item => !item.IsMoneyIn)
                .Sum(item => item.Amount);
        }

        var totalBudget = previousBudgets.Sum(item => item.Amount);
        return new BudgetPreviousPeriod(
            previousSalary.Month,
            totalBudget,
            totalSpend,
            totalSpend - totalBudget);
    }

    private static byte[] ProtectDocument(
        byte[] content,
        string password,
        CancellationToken ct)
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"zaka-{Guid.NewGuid():N}.pdf");
        var outputPath = Path.Combine(Path.GetTempPath(), $"zaka-{Guid.NewGuid():N}.pdf");

        try
        {
            File.WriteAllBytes(inputPath, content);
            ct.ThrowIfCancellationRequested();
            QuestPDF.Fluent.DocumentOperation
                .LoadFile(inputPath)
                .Encrypt(new QuestPDF.Fluent.DocumentOperation.Encryption256Bit
                {
                    UserPassword = password,
                    OwnerPassword = Convert.ToHexString(Guid.NewGuid().ToByteArray()),
                    AllowPrinting = true,
                    AllowContentExtraction = false,
                    AllowAnnotation = false,
                    AllowAssembly = false,
                    AllowFillingForms = false,
                    EncryptMetadata = true
                })
                .Save(outputPath);
            ct.ThrowIfCancellationRequested();

            return File.ReadAllBytes(outputPath);
        }
        finally
        {
            if (File.Exists(inputPath))
                File.Delete(inputPath);
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    private static void Compose(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetReportType reportType,
        BudgetAnalysisInsight? analysis,
        CancellationToken ct)
    {
        if (reportType == BudgetReportType.Standard)
            StandardCoverPage(document, report, ct);
        else
        {
            AdvancedCoverPage(document, report, analysis!, ct);
            KeyInsightsPage(document, report, analysis!, ct);
        }
        OverviewPage(document, report, analysis, ct);
        CategoryPage(document, report, ct);
        SpendingAnalysisPage(document, report, analysis, ct);
        DailySpendPages(document, report, analysis, ct);
        TransactionPages(document, report, ct);
        if (reportType == BudgetReportType.Advanced)
        {
            SummaryPage(document, report, ct);
            RecommendationsPage(document, report, analysis!, ct);
        }
    }

    private static void StandardCoverPage(
        IDocumentContainer document,
        BudgetReportData report,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report, "STANDARD REPORT");
            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();
                ReportHero(column, report);
                column.Item().PaddingTop(14).Element(container => MetricCards(container, report));
                column.Item().PaddingTop(20).Text("Period summary").FontSize(20).Bold();
                column.Item().PaddingTop(5).Text("Final calculated results for the budget period.");
                column.Item().PaddingTop(12).Element(container => PeriodSummaryTable(container, report));
            });
        });
    }

    private static void AdvancedCoverPage(
        IDocumentContainer document,
        BudgetReportData report,
        BudgetAnalysisInsight analysis,
        CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report, "ADVANCED REPORT");

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();

                ReportHero(column, report);
                column.Item().PaddingTop(14).Element(container => MetricCards(container, report));

                column.Item().PaddingTop(18).Text("Executive summary").FontSize(18).Bold();
                column.Item().PaddingTop(10).Element(container => NarrativeTable(container, analysis.ExecutiveSummary));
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
                    "Visual comparisons of planned spending, actual spending and overspend contribution.");

                column.Item()
                    .AspectRatio(700f / 350f)
                    .Svg(BuildBudgetActualChart(report.Categories))
                    .FitArea();

                if (analysis == null)
                {
                    column.Item().PaddingTop(10).AlignCenter().Width(340)
                        .AspectRatio(340f / 260f)
                        .Svg(BuildOverspendChart(report))
                        .FitArea();
                }
                else
                {
                    column.Item().PaddingTop(10).Row(row =>
                    {
                        row.Spacing(10);
                        row.RelativeItem()
                            .AspectRatio(340f / 260f)
                            .Svg(BuildOverspendChart(report))
                            .FitArea();
                        row.RelativeItem().Element(container => InsightBox(container, "Interpretation", analysis.PerformanceInterpretation, Soft, Border));
                    });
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
                    "Budget, actual spend and utilisation for every category. Indented rows show how much each subcategory contributed within its parent category.");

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
                        DarkHeader(header.Cell(), "Budget");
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
                        ParentCategoryDataCell(table.Cell(), Percent(category.BudgetAmount, report.Income), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), Money(category.BudgetAmount), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), Money(category.Actual), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), Money(category.Variance), parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), $"{category.Usage:0.0}%", parentBackground, true);
                        ParentCategoryDataCell(table.Cell(), category.StatusLabel, parentBackground, false, category.StatusColor);

                        foreach (var subcategory in category.Transactions
                            .Where(item => !string.IsNullOrWhiteSpace(item.Category) &&
                                !string.Equals(item.Category, category.Name, StringComparison.OrdinalIgnoreCase))
                            .GroupBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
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
                    "Daily spending totals across the budget period.");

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
                        PurpleHeader(header.Cell(), "Date");
                        PurpleHeader(header.Cell(), "Daily spend");
                        PurpleHeader(header.Cell(), "Share of total spend");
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

                if (analysis != null)
                    column.Item().PaddingTop(12).Element(container => InsightBox(container, "What the daily pattern shows", analysis.DailyPatternInterpretation, Soft, Border));
            });
        });
    }

    private static void TransactionPages(IDocumentContainer document, BudgetReportData report, CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                SectionHeading(
                    column,
                    "Transaction appendix",
                    "Transactions grouped by the category used in this report.");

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

    private static void SummaryPage(IDocumentContainer document, BudgetReportData report, CancellationToken ct)
    {
        document.Page(page =>
        {
            PageDefaults(page, report);

            page.Content().Column(column =>
            {
                ct.ThrowIfCancellationRequested();

                SectionHeading(
                    column,
                    "Period summary",
                    "Final calculated results for the budget period.");

                column.Item().Element(container => PeriodSummaryTable(container, report));
                column.Item().PaddingTop(15).Text("Reporting note").FontSize(13).Bold();
                column.Item().PaddingTop(5)
                    .Text("Cash remaining is not automatically treated as savings. It becomes confirmed savings only when allocated to a savings account, investment or financial goal.")
                    .FontSize(9)
                    .LineHeight(1.3f);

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
                column.Item().PaddingTop(12).Text("Spending highlights").FontSize(16).Bold();
                column.Item().PaddingTop(8).Element(container => NarrativeTable(container, analysis.SpendingHighlights));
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
                SectionHeading(column, "Spending analysis", "Current budget performance compared with the previous month.");
                column.Item().AspectRatio(700f / 310f).Svg(BuildPeriodComparisonChart(report)).FitArea();
                column.Item().PaddingTop(12).Element(container => PeriodComparisonTable(container, report));
                if (analysis != null)
                    column.Item().PaddingTop(14).Element(container => InsightBox(container, "Comparison summary", analysis.ComparisonSummary, Soft, Border));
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
                left.Item().PaddingTop(8).Text(report.Salary.Month.ToString("MMMM yyyy")).FontSize(20).Bold().FontColor(Colors.White);
                left.Item().PaddingTop(18).Text($"Budget period: {report.Salary.PeriodStartDate:dd MMMM yyyy} - {report.Salary.PeriodEndDate:dd MMMM yyyy}").FontSize(8).FontColor(Colors.White);
            });
            row.RelativeItem().Column(right =>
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

    private static void PeriodSummaryTable(IContainer container, BudgetReportData report)
    {
        var rows = new[]
        {
            ("Budget period", $"{report.Salary.PeriodStartDate:dd MMMM yyyy} - {report.Salary.PeriodEndDate:dd MMMM yyyy}"),
            ("Income", Money(report.Income)), ("Total category budget", Money(report.TotalBudget)),
            ("Actual spend", Money(report.TotalSpend)), ("Net category result", report.ResultDetail),
            ("Cash remaining", Money(report.CashRemaining)), ("Cash retention rate", Percent(report.CashRemaining, report.Income)),
            ("Overspent categories", report.Overspent.Count.ToString()), ("Underspent categories", report.Underspent.Count.ToString()),
            ("On-budget categories", report.OnBudget.Count.ToString()), ("Expense transactions", report.TransactionCount.ToString())
        };
        container.Table(table =>
        {
            table.ColumnsDefinition(columns => { columns.RelativeColumn(); columns.RelativeColumn(1.1f); });
            table.Header(header => { DarkHeader(header.Cell(), "Measure"); DarkHeader(header.Cell(), "Result"); });
            foreach (var row in rows) { DataCell(table.Cell(), row.Item1, Soft); DataCell(table.Cell(), row.Item2, "#FFFFFF"); }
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
            if (report.PreviousPeriod != null)
            {
                DataCell(table.Cell(), report.PreviousPeriod.Month.ToString("MMMM yyyy"), "#FFFFFF");
                DataCell(table.Cell(), Money(report.PreviousPeriod.TotalBudget), "#FFFFFF");
                DataCell(table.Cell(), Money(report.PreviousPeriod.TotalSpend), "#FFFFFF");
                DataCell(table.Cell(), VarianceLabel(report.PreviousPeriod.Variance), "#FFFFFF");
            }
            DataCell(table.Cell(), report.Salary.Month.ToString("MMMM yyyy"), PurpleLight);
            DataCell(table.Cell(), Money(report.TotalBudget), PurpleLight);
            DataCell(table.Cell(), Money(report.TotalSpend), PurpleLight);
            DataCell(table.Cell(), VarianceLabel(report.Variance), PurpleLight);
        });
    }

    private static string BuildPeriodComparisonChart(BudgetReportData report)
    {
        var values = report.PreviousPeriod == null
            ? new[] { (report.Salary.Month.ToString("MMM yyyy"), report.TotalBudget, report.TotalSpend) }
            : new[] { (report.PreviousPeriod.Month.ToString("MMM yyyy"), report.PreviousPeriod.TotalBudget, report.PreviousPeriod.TotalSpend), (report.Salary.Month.ToString("MMM yyyy"), report.TotalBudget, report.TotalSpend) };
        var max = NiceAxisMaximum(values.SelectMany(item => new[] { item.Item2, item.Item3 }).Max(), 5);
        var svg = SvgStart(700, 310);
        for (var tick = 0; tick <= 5; tick++)
        {
            var y = 250 - tick * 40d; var value = max * tick / 5;
            svg.Append($"<line x1='60' y1='{SvgNumber(y)}' x2='670' y2='{SvgNumber(y)}' stroke='#E5E7EB'/><text x='52' y='{SvgNumber(y + 3)}' text-anchor='end' font-size='7'>{AxisValue(value)}</text>");
        }
        var group = 500d / values.Length;
        for (var index = 0; index < values.Length; index++)
        {
            var center = 120 + index * group + group / 2; var bh = (double)(values[index].Item2 / max) * 200; var ah = (double)(values[index].Item3 / max) * 200;
            svg.Append($"<rect x='{SvgNumber(center - 45)}' y='{SvgNumber(250 - bh)}' width='45' height='{SvgNumber(bh)}' fill='{PurpleAccent}'/><rect x='{SvgNumber(center)}' y='{SvgNumber(250 - ah)}' width='45' height='{SvgNumber(ah)}' fill='{Ink}'/><text x='{SvgNumber(center)}' y='270' text-anchor='middle' font-size='8'>{values[index].Item1}</text>");
        }
        svg.Append("<line x1='60' y1='250' x2='670' y2='250' stroke='#333'/><text x='580' y='22' font-size='8'>Budget</text><rect x='560' y='14' width='12' height='8' fill='#6D47FF'/><text x='640' y='22' font-size='8'>Actual</text><rect x='620' y='14' width='12' height='8' fill='#171717'/></svg>");
        return svg.ToString();
    }

    private static string VarianceLabel(decimal variance) => variance > 0 ? $"{Money(variance)} above budget" : variance < 0 ? $"{Money(Math.Abs(variance))} below budget" : "On budget";

    private static void PageDefaults(PageDescriptor page, BudgetReportData report, string? reportLabel = null)
    {
        page.Size(PageSizes.A4);
        page.PageColor(Colors.White);
        page.MarginHorizontal(36);
        page.MarginVertical(24);
        page.DefaultTextStyle(style => style.FontSize(9).FontColor(Ink));

        page.Header().Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Element(ZakaInsightsWordmark);
                row.ConstantItem(112).Element(KMLabsWordmark);
            });
            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Border);
            if (reportLabel != null) column.Item().PaddingTop(6).AlignRight().Text(reportLabel).FontSize(6).FontColor(Muted);
        });

        page.Footer().Column(column =>
        {
            column.Item().LineHorizontal(1).LineColor(Border);
            column.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem()
                    .Text($"Budget Insight Report - {report.Salary.Month:MMMM yyyy}")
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
                .Svg("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 28 28'><rect width='28' height='28' rx='5' fill='#171717'/><path d='M8 7.5h12.5l-6.2 5.2h5.3L8.2 21h-2l6.4-6.2H7.4l6.4-5.2H8z' fill='#fff'/></svg>")
                .FitArea();
            row.ConstantItem(8);
            row.RelativeItem().AlignMiddle().Text("ZakaInsights").FontSize(14).Bold();
        });
    }

    private static void KMLabsWordmark(IContainer container)
    {
        container.AlignRight().Row(row =>
        {
            row.ConstantItem(32)
                .Height(24)
                .AlignMiddle()
                .Svg("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 36 24'><path d='M1 2h4v8l7-8h5l-9 10 9 10h-5l-7-8v8H1z' fill='#171717'/><path d='M17 22V2h4l5.5 8L32 2h4v20h-4V9l-5.5 8L21 9v13z' fill='#171717'/></svg>")
                .FitArea();
            row.ConstantItem(6);
            row.RelativeItem().AlignMiddle().Text("KMLabs").FontSize(13).Bold();
        });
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
            .Background(background)
            .Border(1)
            .BorderColor(Border)
            .Padding(9)
            .Column(column =>
            {
                column.Item().Text(label).FontSize(8).Bold().FontColor(Colors.Grey.Darken1);
                column.Item().PaddingTop(8).Text(Money(value)).FontSize(14).Bold().FontColor(valueColor);
                column.Item().PaddingTop(9).Text(note).FontSize(7).FontColor(Colors.Grey.Darken1);
            });
    }

    private static void ExecutiveSummaryTable(IContainer container, BudgetReportData report)
    {
        var rows = new[]
        {
            ("Overall performance", report.OverallNarrative),
            ("Overspent categories", $"{report.Overspent.Count} categories exceeded budget by a combined {Money(report.TotalOverspend)}."),
            ("Underspent categories", $"{report.Underspent.Count} categories remained below budget by a combined {Money(report.TotalUnderspend)}."),
            ("Largest category", report.LargestCategoryNarrative),
            ("Largest overspend", report.LargestOverspendNarrative)
        };

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(110);
                columns.RelativeColumn();
            });

            foreach (var row in rows)
            {
                table.Cell()
                    .Background(Soft)
                    .Border(.5f)
                    .BorderColor(Border)
                    .Padding(9)
                    .Text(row.Item1)
                    .FontSize(8.5f)
                    .Bold();

                table.Cell()
                    .Border(.5f)
                    .BorderColor(Border)
                    .Padding(9)
                    .Text(row.Item2)
                    .FontSize(8.5f)
                    .LineHeight(1.3f);
            }
        });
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
                row.RelativeItem().Text($"Budget: {Money(category.BudgetAmount)}").FontSize(8).FontColor(Colors.Grey.Darken1);
                row.RelativeItem().Text($"Actual: {Money(category.Actual)}").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
    }

    private static void CategoryNarratives(
        ColumnDescriptor column,
        string heading,
        IReadOnlyList<BudgetReportCategory> categories,
        bool overspent,
        decimal total,
        CancellationToken ct)
    {
        if (categories.Count == 0)
            return;

        column.Item().PaddingTop(12).Text(heading).FontSize(13.5f).Bold();

        foreach (var category in categories)
        {
            ct.ThrowIfCancellationRequested();

            var detail = overspent
                ? $"{Money(category.Variance)} above budget, {category.Usage:0.0}% utilisation and {Percent(category.Variance, total)} of total overspending."
                : $"{Money(Math.Abs(category.Variance))} below budget with {category.Usage:0.0}% utilisation.";

            column.Item()
                .PaddingTop(4)
                .Text(text =>
                {
                    text.DefaultTextStyle(style => style
                        .FontSize(8.5f)
                        .LineHeight(1.15f));

                    text.Span($"{category.Name}: ").Bold();
                    text.Span(detail);
                });
        }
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

    private static void PurpleHeader(IContainer container, string text)
    {
        container
            .Background(PurpleAccent)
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

    private static string BuildBudgetActualChart(IReadOnlyList<BudgetReportCategory> categories)
    {
        const int width = 700;
        const int height = 350;
        const double plotLeft = 58;
        const double plotTop = 42;
        const double plotRight = 680;
        const double plotBottom = 248;

        var items = categories.ToList();
        var maxValue = items
            .SelectMany(item => new[] { item.BudgetAmount, item.Actual })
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
        svg.Append("<text x='350' y='20' text-anchor='middle' font-size='13'>Budget vs Actual by Category</text>");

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
            var budgetHeight = (double)(item.BudgetAmount / axisMaximum) * plotHeight;
            var actualHeight = (double)(item.Actual / axisMaximum) * plotHeight;
            var budgetX = centerX - barWidth - 1d;
            var actualX = centerX + 1d;

            svg.Append($"<rect x='{SvgNumber(budgetX)}' y='{SvgNumber(plotBottom - budgetHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(budgetHeight)}' fill='{PurpleAccent}'/>");
            svg.Append($"<rect x='{SvgNumber(actualX)}' y='{SvgNumber(plotBottom - actualHeight)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(actualHeight)}' fill='{Ink}'/>");

            var labelX = centerX + 4d;
            var labelY = plotBottom + 18d;
            svg.Append($"<text x='{SvgNumber(labelX)}' y='{SvgNumber(labelY)}' text-anchor='end' font-size='{SvgNumber(labelFontSize)}' transform='rotate(-35 {SvgNumber(labelX)} {SvgNumber(labelY)})'>{Escape(item.Name)}</text>");
        }

        svg.Append("<rect x='565' y='28' width='10' height='7' fill='#6D47FF'/>");
        svg.Append("<text x='579' y='35' font-size='8'>Budget</text>");
        svg.Append("<rect x='625' y='28' width='10' height='7' fill='#171717'/>");
        svg.Append("<text x='639' y='35' font-size='8'>Actual</text>");
        svg.Append("<text x='370' y='342' text-anchor='middle' font-size='8'>Category</text>");
        svg.Append("</svg>");

        return svg.ToString();
    }

    private static string BuildSpendingMixChart(BudgetReportData report)
    {
        const int width = 340;
        const int height = 260;
        const double centerX = 170;
        const double centerY = 140;
        const double radius = 75;
        const double strokeWidth = 30;

        var svg = SvgStart(width, height);
        svg.Append("<text x='170' y='18' text-anchor='middle' font-size='11'>Actual Spending Mix</text>");

        var circumference = 2d * Math.PI * radius;
        var offset = 0d;

        for (var index = 0; index < report.Categories.Count; index++)
        {
            var share = report.TotalSpend <= 0m
                ? 0d
                : (double)(report.Categories[index].Actual / report.TotalSpend);
            var length = share * circumference;

            svg.Append(
                $"<circle cx='{SvgNumber(centerX)}' cy='{SvgNumber(centerY)}' r='{SvgNumber(radius)}' " +
                $"fill='none' stroke='{ChartColors[index % ChartColors.Length]}' stroke-width='{SvgNumber(strokeWidth)}' " +
                $"stroke-dasharray='{SvgNumber(length)} {SvgNumber(circumference - length)}' " +
                $"stroke-dashoffset='{SvgNumber(-offset)}' transform='rotate(-90 {SvgNumber(centerX)} {SvgNumber(centerY)})'/>");

            offset += length;
        }

        svg.Append($"<text x='170' y='136' text-anchor='middle' font-size='16' font-weight='bold'>{Escape(Money(report.TotalSpend))}</text>");
        svg.Append("<text x='170' y='153' text-anchor='middle' font-size='8'>Total spend</text>");
        svg.Append("</svg>");

        return svg.ToString();
    }

    private static string BuildOverspendChart(BudgetReportData report)
    {
        const int width = 340;
        const int height = 260;
        const double plotLeft = 122;
        const double plotRight = 326;
        const double plotTop = 42;
        const double plotBottom = 220;

        var items = report.Overspent.Take(5).ToList();
        var svg = SvgStart(width, height);
        svg.Append("<text x='170' y='18' text-anchor='middle' font-size='10'>Contribution to Total Overspending</text>");

        if (items.Count == 0)
        {
            svg.Append("<text x='170' y='130' text-anchor='middle' font-size='9' fill='#6B6B76'>No categories exceeded budget.</text></svg>");
            return svg.ToString();
        }

        var tickCount = 4;
        var axisMaximum = NiceAxisMaximum(items.Max(item => item.Variance), tickCount);
        var plotWidth = plotRight - plotLeft;
        var rowHeight = (plotBottom - plotTop) / items.Count;
        var barHeight = Math.Min(24d, rowHeight * .58d);

        for (var tick = 0; tick <= tickCount; tick++)
        {
            var value = axisMaximum * tick / tickCount;
            var x = plotLeft + plotWidth * tick / tickCount;

            svg.Append($"<line x1='{SvgNumber(x)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(x)}' y2='{SvgNumber(plotBottom)}' stroke='#E5E7EB' stroke-width='1'/>");
            svg.Append($"<text x='{SvgNumber(x)}' y='{SvgNumber(plotBottom + 13)}' text-anchor='middle' font-size='7' fill='#555'>{Escape(AxisValue(value))}</text>");
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var centerY = plotTop + rowHeight * index + rowHeight / 2d;
            var y = centerY - barHeight / 2d;
            var barWidth = (double)(item.Variance / axisMaximum) * plotWidth;

            svg.Append($"<text x='{SvgNumber(plotLeft - 7)}' y='{SvgNumber(centerY + 3)}' text-anchor='end' font-size='7.5'>{Escape(item.Name)}</text>");
            svg.Append($"<rect x='{SvgNumber(plotLeft)}' y='{SvgNumber(y)}' width='{SvgNumber(barWidth)}' height='{SvgNumber(barHeight)}' fill='{Red}'/>");
            svg.Append($"<text x='{SvgNumber(Math.Min(plotRight - 2d, plotLeft + barWidth + 5d))}' y='{SvgNumber(centerY + 3)}' font-size='7'>{Escape(Percent(item.Variance, report.TotalOverspend))}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='224' y='254' text-anchor='middle' font-size='7.5'>Amount above budget (Rand)</text>");
        svg.Append("</svg>");

        return svg.ToString();
    }

    private static string BuildDailyChart(IReadOnlyList<DailySpend> days)
    {
        const int width = 700;
        const int height = 340;
        const double plotLeft = 60;
        const double plotTop = 42;
        const double plotRight = 685;
        const double plotBottom = 255;

        var svg = SvgStart(width, height);
        svg.Append("<text x='350' y='20' text-anchor='middle' font-size='13'>Daily Spending Across the Budget Period</text>");

        if (days.Count == 0)
        {
            svg.Append("<text x='350' y='165' text-anchor='middle' font-size='10' fill='#6B6B76'>No daily spending was recorded.</text></svg>");
            return svg.ToString();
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

        svg.Append($"<polygon points='{areaPoints}' fill='#DCECF6' fill-opacity='0.85'/>");
        svg.Append($"<polyline points='{linePoints}' fill='none' stroke='{PurpleAccent}' stroke-width='2.5'/>");

        foreach (var point in coordinates)
            svg.Append($"<circle cx='{SvgNumber(point.X)}' cy='{SvgNumber(point.Y)}' r='3.2' fill='{PurpleAccent}'/>");

        var tickIndexes = SelectTickIndexes(days.Count, 7);
        foreach (var index in tickIndexes)
        {
            var x = coordinates[index].X;
            var label = days[index].Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            svg.Append($"<text x='{SvgNumber(x)}' y='{SvgNumber(plotBottom + 24)}' text-anchor='end' font-size='7' transform='rotate(-35 {SvgNumber(x)} {SvgNumber(plotBottom + 24)})'>{Escape(label)}</text>");
        }

        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotTop)}' x2='{SvgNumber(plotLeft)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append($"<line x1='{SvgNumber(plotLeft)}' y1='{SvgNumber(plotBottom)}' x2='{SvgNumber(plotRight)}' y2='{SvgNumber(plotBottom)}' stroke='#555'/>");
        svg.Append("<text x='16' y='150' text-anchor='middle' font-size='8' transform='rotate(-90 16 150)'>Daily spend (Rand)</text>");
        svg.Append("<text x='370' y='330' text-anchor='middle' font-size='8'>Date</text>");
        svg.Append("</svg>");

        return svg.ToString();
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

        if (Math.Abs(value) >= 1_000m)
            return $"{value / 1_000m:0.#}K";

        return value.ToString("0", CultureInfo.InvariantCulture);
    }

    private static StringBuilder SvgStart(int width, int height)
    {
        return new StringBuilder(
            $"<svg xmlns='http://www.w3.org/2000/svg' " +
            $"viewBox='0 0 {width} {height}' " +
            $"preserveAspectRatio='xMidYMid meet' " +
            $"font-family='Lato' fill='{Ink}'>" +
            "<rect width='100%' height='100%' fill='white'/>");
    }

    private static string SvgNumber(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Escape(string value) =>
        System.Security.SecurityElement.Escape(value) ?? string.Empty;

    private static string Money(decimal value) =>
        value.ToString("C", CurrencyCulture);

    private static string SignedMoney(decimal value) =>
        value > 0m ? $"+{Money(value)}" : Money(value);

    private static string Percent(decimal value, decimal total) =>
        total <= 0m ? "0.0%" : $"{value / total * 100m:0.0}%";

    private static string PercentOfIncome(decimal value, decimal income) =>
        $"{Percent(value, income)} of income";

    private static string GetId(BudgetSalary salary) =>
        $"budget-{salary.Id}-{salary.Month:yyyy-MM}";

    private static GeneratedDocumentInfo ToInfo(BudgetSalary salary) =>
        new(
            GetId(salary),
            $"Budget | {salary.Month:MMMM yyyy}",
            $"{salary.PeriodStartDate:dd MMM yyyy} - {salary.PeriodEndDate:dd MMM yyyy}",
            $"ZakaInsights_Budget_Report_{salary.Month:MMMM_yyyy}.pdf",
            ContentType,
            salary.PeriodStartDate,
            salary.PeriodEndDate);

    private sealed class BudgetReportData
    {
        public BudgetReportData(
            BudgetSalary salary,
            IReadOnlyList<BudgetReportCategory> categories,
            BudgetPreviousPeriod? previousPeriod)
        {
            Salary = salary;
            Categories = categories;
            PreviousPeriod = previousPeriod;
            DailySpend = BuildDailySpend(salary, categories);
            DailySpendRows = DailySpend.Where(item => item.Amount != 0m).ToList();
        }

        public BudgetSalary Salary { get; }
        public IReadOnlyList<BudgetReportCategory> Categories { get; }
        public IReadOnlyList<DailySpend> DailySpend { get; }
        public IReadOnlyList<DailySpend> DailySpendRows { get; }
        public BudgetPreviousPeriod? PreviousPeriod { get; }
        public decimal Income => Salary.Amount;
        public decimal TotalBudget => Categories.Sum(item => item.BudgetAmount);
        public decimal TotalSpend => Categories.Sum(item => item.Actual);
        public decimal CashRemaining => Income - TotalSpend;
        public decimal Variance => TotalSpend - TotalBudget;

        public IReadOnlyList<BudgetReportCategory> Overspent => Categories
            .Where(item => item.Status == BudgetStatus.Overspent)
            .OrderByDescending(item => item.Variance)
            .ToList();

        public IReadOnlyList<BudgetReportCategory> Underspent => Categories
            .Where(item => item.Status == BudgetStatus.Underspent)
            .OrderByDescending(item => Math.Abs(item.Variance))
            .ToList();

        public IReadOnlyList<BudgetReportCategory> OnBudget => Categories
            .Where(item => item.Status == BudgetStatus.OnBudget)
            .ToList();

        public IReadOnlyList<BudgetReportCategory> TransactionCategories => Categories
            .Where(item => item.Status == BudgetStatus.Overspent && item.Transactions.Count > 0)
            .Concat(Categories.Where(item => item.Status == BudgetStatus.OnBudget && item.Transactions.Count > 0))
            .Concat(Categories.Where(item => item.Status == BudgetStatus.Underspent && item.Transactions.Count > 0))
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

                if (Categories.Count > 0)
                {
                    var largest = Categories.MaxBy(item => item.Actual)!;
                    findings.Add($"{largest.Name} represented {Percent(largest.Actual, TotalSpend)} of total spending.");
                }
                else
                {
                    findings.Add("No category spending was recorded.");
                }

                findings.Add($"{Categories.Count(item => item.Usage >= 110m)} categories used at least 110% of their budgets.");
                findings.Add($"{Categories.Count(item => item.Usage <= 80m)} categories used 80% or less of their budgets.");

                return findings;
            }
        }

        public IReadOnlyList<(string Title, string Result)> CalculatedFindings =>
        [
            ("Largest overspend", Overspent.Count == 0 ? "None" : $"{Overspent[0].Name}: {Money(Overspent[0].Variance)}"),
            ("Top three overspends", $"{Percent(Overspent.Take(3).Sum(item => item.Variance), TotalOverspend)} of all overspending"),
            ("Largest spending category", Categories.Count == 0 ? "None" : $"{Categories.MaxBy(item => item.Actual)!.Name}: {Percent(Categories.Max(item => item.Actual), TotalSpend)} of total spend"),
            ("Categories using at least 110%", Categories.Count(item => item.Usage >= 110m).ToString()),
            ("Categories using 80% or less", Categories.Count(item => item.Usage <= 80m).ToString())
        ];

        public BudgetAnalysisInput ToAnalysisInput()
        {
            var transactions = Categories.SelectMany(category => category.Transactions).ToList();
            var previous = PreviousPeriod == null
                ? null
                : new BudgetAnalysisPreviousPeriod(
                    PreviousPeriod.Month.ToString("MMMM yyyy"),
                    Money(PreviousPeriod.TotalBudget),
                    Money(PreviousPeriod.TotalSpend),
                    VarianceLabel(PreviousPeriod.Variance),
                    SignedMoney(TotalSpend - PreviousPeriod.TotalSpend),
                    PercentageMovement(TotalSpend, PreviousPeriod.TotalSpend),
                    SignedMoney(Variance - PreviousPeriod.Variance),
                    OverspendMovement(Variance, PreviousPeriod.Variance));

            return new BudgetAnalysisInput(
                $"{Salary.PeriodStartDate:dd MMMM yyyy} - {Salary.PeriodEndDate:dd MMMM yyyy}",
                Money(Income),
                Money(TotalBudget),
                Money(TotalSpend),
                VarianceLabel(Variance),
                Money(CashRemaining),
                Percent(CashRemaining, Income),
                previous,
                Categories.Select(category => new BudgetAnalysisCategory(
                    category.Name,
                    Money(category.BudgetAmount),
                    Money(category.Actual),
                    VarianceLabel(category.Variance),
                    $"{category.Usage:0.0}%",
                    Percent(category.Actual, TotalSpend),
                    category.Transactions.Count,
                    category.Transactions.OrderByDescending(item => item.Amount).Take(3)
                        .Select(item => new BudgetAnalysisTransaction(
                            item.Description,
                            Money(item.Amount),
                            item.Date.ToString("dd MMMM yyyy"))).ToList(),
                    category.Transactions
                        .Where(item => !string.IsNullOrWhiteSpace(item.Category) &&
                            !string.Equals(item.Category, category.Name, StringComparison.OrdinalIgnoreCase))
                        .GroupBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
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
                BuildPeriodSegments(transactions),
                transactions
                    .Where(item => !string.IsNullOrWhiteSpace(item.Description))
                    .GroupBy(item => new { item.Description, item.Category })
                    .Where(group => group.Count() >= 2)
                    .OrderByDescending(group => group.Sum(item => item.Amount))
                    .Take(12)
                    .Select(group => new BudgetAnalysisSpendingGroup(
                        group.Key.Description,
                        group.Key.Category,
                        Money(group.Sum(item => item.Amount)),
                        Percent(group.Sum(item => item.Amount), TotalSpend),
                        group.Count(),
                        Money(group.Average(item => item.Amount)),
                        Money(group.Max(item => item.Amount))))
                    .ToList(),
                TransactionCount);
        }

        private IReadOnlyList<BudgetAnalysisPeriodSegment> BuildPeriodSegments(
            IReadOnlyList<BudgetTransaction> transactions)
        {
            var start = Salary.PeriodStartDate.Date;
            var end = Salary.PeriodEndDate.Date;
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
            BudgetSalary salary,
            IReadOnlyList<BudgetReportCategory> categories)
        {
            var totals = categories
                .SelectMany(item => item.Transactions)
                .GroupBy(item => item.Date.Date)
                .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

            var start = salary.PeriodStartDate.Date;
            var end = salary.PeriodEndDate.Date;

            if (end < start)
                (start, end) = (end, start);

            var result = new List<DailySpend>();
            for (var date = start; date <= end; date = date.AddDays(1))
                result.Add(new DailySpend(date, totals.GetValueOrDefault(date)));

            return result;
        }
    }

    private sealed class BudgetReportCategory
    {
        public BudgetReportCategory(Budget budget, IReadOnlyList<BudgetTransaction> transactions)
        {
            Budget = budget;
            Transactions = transactions;
        }

        public Budget Budget { get; }
        public IReadOnlyList<BudgetTransaction> Transactions { get; }
        public string Name => Budget.Name;
        public decimal BudgetAmount => Budget.Amount;
        public decimal Actual => Transactions.Sum(item => item.Amount);
        public decimal Variance => Actual - BudgetAmount;
        public decimal Usage => BudgetAmount <= 0m ? Actual > 0m ? 100m : 0m : Actual / BudgetAmount * 100m;
        public BudgetStatus Status => Actual > BudgetAmount ? BudgetStatus.Overspent : Actual == BudgetAmount ? BudgetStatus.OnBudget : BudgetStatus.Underspent;
        public string StatusLabel => Status switch
        {
            BudgetStatus.Overspent => "Overspent",
            BudgetStatus.OnBudget => "On budget",
            _ => "Underspent"
        };

        public string StatusColor => Status switch
        {
            BudgetStatus.Overspent => Red,
            BudgetStatus.OnBudget => Muted,
            _ => Green
        };

        public string StatusBackground => Status switch
        {
            BudgetStatus.Overspent => RedLight,
            BudgetStatus.OnBudget => "#F3F3F6",
            _ => GreenLight
        };
    }

    private sealed record DailySpend(DateTime Date, decimal Amount);
    private sealed record BudgetPreviousPeriod(DateTime Month, decimal TotalBudget, decimal TotalSpend, decimal Variance);

    private enum BudgetStatus
    {
        Overspent,
        OnBudget,
        Underspent
    }
}
