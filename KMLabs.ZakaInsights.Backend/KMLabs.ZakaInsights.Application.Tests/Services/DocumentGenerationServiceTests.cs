using System.Globalization;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Benefits;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Salary;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using NSubstitute;
using UglyToad.PdfPig;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DocumentGenerationServiceTests
{
    private IBudgetService _budgetService = null!;
    private ISalaryService _salaryService = null!;
    private ISavingsService _savingsService = null!;
    private IBenefitsService _benefitsService = null!;
    private IUserSettingsService _userSettingsService = null!;
    private IDocumentService _documentService = null!;
    private IFeatureAvailabilityService _featureAvailability = null!;
    private IBudgetAnalysisAgent _budgetAnalysisAgent = null!;
    private DocumentGenerationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _budgetService = Substitute.For<IBudgetService>();
        _salaryService = Substitute.For<ISalaryService>();
        _savingsService = Substitute.For<ISavingsService>();
        _benefitsService = Substitute.For<IBenefitsService>();
        _userSettingsService = Substitute.For<IUserSettingsService>();
        _documentService = Substitute.For<IDocumentService>();
        _featureAvailability = Substitute.For<IFeatureAvailabilityService>();
        _budgetAnalysisAgent = Substitute.For<IBudgetAnalysisAgent>();
        _userSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new FinancialSettings(true, true, SpendingAnalysisPeriod.PreviousMonth));
        _savingsService.GetSavingsAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<SavingsAccountInfo>());
        _savingsService.GetAccountMovementsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<SavingsAccountMovement>());
        _savingsService.GetGoalsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<SavingsGoal>());
        _savingsService.GetGoalsAsOfAsync(
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<SavingsGoal>());
        _benefitsService.GetPetrolCardsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PetrolCardBenefit>());
        _service = new DocumentGenerationService(
            _budgetService,
            _salaryService,
            _savingsService,
            _benefitsService,
            _userSettingsService,
            _documentService,
            _budgetAnalysisAgent,
            _featureAvailability);
    }

    [Test]
    public async Task GetAvailableDocumentsAsync_ReturnsOnlyFinalizedBudgetsNewestFirst()
    {
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateBudget(1, currentMonth.AddMonths(-2)) with { IsFinalized = true },
                CreateBudget(2, currentMonth) with { IsFinalized = true },
                CreateBudget(3, currentMonth.AddMonths(-1)),
                CreateBudget(4, currentMonth.AddMonths(1)) with { IsFinalized = true }
            ]);

        var result = await _service.GetAvailableDocumentsAsync();

        Assert.That(
            result.Select(document => document.Name),
            Is.EqualTo(new[]
            {
                $"Budget | {currentMonth.AddMonths(1):MMMM yyyy}",
                $"Budget | {currentMonth:MMMM yyyy}",
                $"Budget | {currentMonth.AddMonths(-2):MMMM yyyy}"
            }));
    }

    [Test]
    public async Task GenerateAsync_FinalizedCurrentMonth_ReturnsPreviouslyStoredDocument()
    {
        _featureAvailability.IsEnabledAsync(FeatureNames.PersistBudgetReportDocuments, Arg.Any<CancellationToken>())
            .Returns(true);
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var budget = CreateBudget(8, currentMonth) with { IsFinalized = true };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        var storageKey = $"budget-document:v22:{budget.Id}:{budget.Month:yyyy-MM}:spending-PreviousMonth:savings-PreviousMonth:income-True:transactions-True:savings-content-True:benefits-True:ai-insights-False";
        _documentService.GetByStorageKeyAsync(
                storageKey,
                Arg.Any<CancellationToken>())
            .Returns(new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                [4, 5, 6],
                "application/pdf",
                "current-month.pdf"));

        var result = await _service.GenerateAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        Assert.Multiple(() =>
        {
            Assert.That(result.FileName, Is.EqualTo("current-month.pdf"));
            Assert.That(result.Content, Is.EqualTo(new byte[] { 4, 5, 6 }));
        });
        await _documentService.Received(1).GetByStorageKeyAsync(
            storageKey,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GenerateFinalizedAsync_RetentionOff_ProtectsAndReturnsPdfWithoutStorage()
    {
        var budget = CreateBudget(18, new DateTime(2026, 5, 1)) with { IsFinalized = true };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>()).Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>()).Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>()).Returns([]);
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                Assert.That(call.ArgAt<Stream>(0).Length, Is.GreaterThan(0));
                return new DocumentDownload([1, 2, 3], "application/pdf", call.ArgAt<string>(1));
            });

        var document = await _service.GenerateFinalizedAsync(budget.Id);

        Assert.That(document.Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(document.ContentType, Is.EqualTo("application/pdf"));
        await _documentService.Received(1).ProtectGeneratedAsync(
            Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        await _documentService.DidNotReceiveWithAnyArgs().GetByStorageKeyAsync(default!, default);
        await _documentService.DidNotReceiveWithAnyArgs()
            .SaveGeneratedAsync(default!, default!, default, default, default!, default!, default, default!, default);
    }

    [Test]
    public async Task GetDeliverableDocumentsAsync_UsesClosedPeriodDate()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateBudget(1, DateTime.Today.AddMonths(1), yesterday),
                CreateBudget(2, DateTime.Today.AddMonths(-1), DateTime.Today)
            ]);

        var result = await _service.GetDeliverableDocumentsAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result.Single().PeriodEnd, Is.EqualTo(yesterday));
    }

    [Test]
    public void GenerateAsync_WhenDocumentPasswordIsMissing_Throws()
    {
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns((string?)null);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GenerateAsync("document-id"));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Set a document password in Settings before viewing documents."));
    }

    [Test]
    public void GenerateAsync_WhenDocumentDoesNotExist_Throws()
    {
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Budget>());

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(
            () => _service.GenerateAsync("missing"));

        Assert.That(exception!.Message, Is.EqualTo("The requested document was not found."));
    }

    [Test]
    public async Task GenerateInterimAsync_ThroughSelectedDate_ExcludesFutureActivityAndDoesNotPersist()
    {
        var month = new DateTime(2026, 1, 1);
        var reportThrough = new DateTime(2026, 1, 15);
        var budget = CreateBudget(15, month);
        var budgetItem = CreateIncomeBudgetItem(budget) with
        {
            Id = 28,
            Name = "Household",
            IsSystemGenerated = false,
            Amount = 1_000m
        };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([budgetItem]);
        _budgetService.GetBudgetItemTransactionsAsync(
                budgetItem.Id,
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new BudgetTransaction(
                    "Discovery",
                    reportThrough,
                    "Included purchase",
                    "Household",
                    125m),
                new BudgetTransaction(
                    "Discovery",
                    reportThrough.AddDays(1),
                    "Future purchase",
                    "Household",
                    875m)
            ]);

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    callInfo.ArgAt<string>(1));
            });

        var result = await _service.GenerateInterimAsync(
            budget.Id,
            reportThrough);

        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text));
        Assert.Multiple(() =>
        {
            Assert.That(
                result.FileName,
                Is.EqualTo("ZakaInsights_Budget_Progress_Report_Through_15_January_2026.pdf"));
            Assert.That(reportText, Does.Contain("Progress tracked through: 15 January 2026"));
            Assert.That(reportText, Does.Contain("Included purchase"));
            Assert.That(reportText, Does.Not.Contain("Future purchase"));
        });
        await _documentService.DidNotReceiveWithAnyArgs()
            .SaveGeneratedAsync(default!, default!, default, default, default!, default!, default, default!, default);
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithSalaryAndAdditionalIncome_IncludesBothInIncome()
    {
        var month = new DateTime(2020, 1, 1);
        var budget = CreateBudget(6, month) with
        {
            PeriodEndDate = month.AddMonths(1).AddDays(-1)
        };
        var incomeBudget = CreateIncomeBudgetItem(budget);
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([incomeBudget]);
        _budgetService.GetBudgetItemTransactionsAsync(
                incomeBudget.Id,
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new BudgetTransaction(
                    "Discovery",
                    new DateTime(2020, 1, 15),
                    "Additional income",
                    "Other Income",
                    734.26m,
                    IsMoneyIn: true)
            ]);
        _salaryService.GetPaySlipAsync(
                month.AddMonths(-1),
                Arg.Any<CancellationToken>())
            .Returns(CreatePaySlip(month.AddMonths(-1), 30_000m));

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        Assert.That(generatedPdf, Is.Not.Null.And.Not.Empty);
        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text))
            .Replace('\u00A0', ' ');
        var currencyCulture = System.Globalization.CultureInfo.GetCultureInfo("en-ZA");
        Assert.Multiple(() =>
        {
            Assert.That(reportText, Does.Contain(
                30_734.26m.ToString("C", currencyCulture).Replace('\u00A0', ' ')));
            Assert.That(reportText, Does.Contain("Salary"));
            Assert.That(reportText, Does.Contain(
                30_000m.ToString("C", currencyCulture).Replace('\u00A0', ' ')));
            Assert.That(reportText, Does.Contain(734.26m.ToString("C", currencyCulture)));
        });
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithOptionalBreakdownsDisabledAndAiUnavailable_OmitsOptionalSections()
    {
        var month = new DateTime(2020, 1, 1);
        var budget = CreateBudget(9, month) with
        {
            PeriodEndDate = month.AddMonths(1).AddDays(-1)
        };
        var budgetItem = CreateIncomeBudgetItem(budget) with
        {
            Id = 11,
            Name = "Household",
            IsSystemGenerated = false,
            Amount = 1_000m,
            SpentAmount = 800m
        };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _userSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new FinancialSettings(
                true,
                true,
                SpendingAnalysisPeriod.PreviousMonth,
                new BudgetReportContentSettings(
                    includeBudgets: true,
                    includeIncomeBreakdown: false,
                    includeTransactionsBreakdown: false,
                    includeSavingsBreakdown: false,
                    includeAiInsights: true,
                    includeBenefits: false)));
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([budgetItem]);
        _budgetService.GetBudgetItemTransactionsAsync(
                budgetItem.Id,
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new BudgetTransaction(
                    "Discovery",
                    new DateTime(2020, 1, 15),
                    "Household purchase",
                    "Household",
                    800m)
            ]);

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        Assert.That(generatedPdf, Is.Not.Null.And.Not.Empty);
        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text));
        Assert.Multiple(() =>
        {
            Assert.That(reportText, Does.Contain("Budget performance overview"));
            Assert.That(reportText, Does.Not.Contain("Income breakdown"));
            Assert.That(reportText, Does.Not.Contain("Transaction appendix"));
            Assert.That(reportText, Does.Not.Contain("Savings account health"));
            Assert.That(reportText, Does.Not.Contain("Savings progress"));
            Assert.That(reportText, Does.Not.Contain("Key insights"));
            Assert.That(reportText, Does.Not.Contain("Recommendations"));
        });
        await _savingsService.DidNotReceive().GetSavingsAccountsAsync(Arg.Any<CancellationToken>());
        await _savingsService.DidNotReceive().GetAccountMovementsAsync(Arg.Any<CancellationToken>());
        await _savingsService.DidNotReceive().GetGoalsAsync(Arg.Any<CancellationToken>());
        await _savingsService.DidNotReceive().GetGoalsAsOfAsync(
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>());
        await _benefitsService.DidNotReceive().GetPetrolCardsAsync(Arg.Any<CancellationToken>());
        await _budgetAnalysisAgent.DidNotReceive().AnalyzeAsync(
            Arg.Any<BudgetAnalysisInput>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithBenefitsEnabled_IncludesMatchingPetrolCardDetails()
    {
        var month = new DateTime(2020, 1, 1);
        var budget = CreateBudget(29, month) with
        {
            PeriodEndDate = month.AddMonths(1).AddDays(-1)
        };
        var budgetItem = CreateIncomeBudgetItem(budget) with
        {
            Id = 41,
            Name = "Household",
            IsSystemGenerated = false,
            Amount = 1_000m,
            SpentAmount = 800m
        };
        var vehicle = new PetrolCardVehicle(
            "Toyota Corolla 1.8 XS",
            "JN 42 TR GP",
            84_126,
            84_738,
            612,
            55m,
            "Unleaded petrol");
        var usage = new PetrolCardUsage(612, 18.4m, 7.9m, 12.7m);
        var transactions = new PetrolCardTransaction[]
        {
            new(
                1,
                new DateTime(2020, 1, 5),
                null,
                "Fuel purchase - Shell Bryanston",
                "Shell Bryanston",
                "Bryanston",
                "Shell",
                84_430,
                304,
                18.4m,
                1_410.20m,
                null,
                null,
                76.64m,
                null,
                null),
            new(
                2,
                new DateTime(2020, 1, 30),
                null,
                "Administration fee",
                null,
                null,
                null,
                null,
                null,
                null,
                117.60m,
                null,
                null,
                null,
                null,
                null)
        };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([budgetItem]);
        _budgetService.GetBudgetItemTransactionsAsync(
                budgetItem.Id,
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<BudgetTransaction>());
        _benefitsService.GetPetrolCardsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new PetrolCardBenefit(
                    1,
                    "Standard Bank",
                    2_000m,
                    [
                        new PetrolCardStatement(
                            1,
                            month.AddMonths(-1),
                            "KMLabs",
                            1_200m,
                            new DateTime(2020, 1, 2, 8, 0, 0, DateTimeKind.Utc),
                            10,
                            vehicle,
                            usage with { LitresFuelled = 15.2m },
                            []),
                        new PetrolCardStatement(
                            2,
                            month,
                            "KMLabs",
                            1_527.80m,
                            new DateTime(2020, 2, 2, 8, 0, 0, DateTimeKind.Utc),
                            11,
                            vehicle,
                            usage,
                            transactions)
                    ])
            ]);

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text));
        Assert.Multiple(() =>
        {
            Assert.That(reportText, Does.Contain("Benefits overview"));
            Assert.That(reportText, Does.Contain("Petrol card performance"));
            Assert.That(reportText, Does.Contain("Toyota Corolla 1.8 XS"));
            Assert.That(reportText, Does.Contain("Statement summary"));
            Assert.That(reportText, Does.Contain("Cost/L"));
            Assert.That(reportText, Does.Contain("Fuel purchase - Shell Bryanston"));
            Assert.That(
                reportText,
                Does.Contain($"{usage.LitresFuelled.ToString("0.0", CultureInfo.GetCultureInfo("en-ZA"))} L"));
            Assert.That(reportText, Does.Contain("Fuel usage trend"));
            Assert.That(reportText, Does.Not.Contain("Company benefit utilisation"));
            Assert.That(reportText, Does.Not.Contain("selected statement"));
            Assert.That(reportText, Does.Not.Contain("imported statements"));
            Assert.That(reportText, Does.Not.Contain("Fuel efficiency"));
        });
        await _benefitsService.Received(1).GetPetrolCardsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithAiInsightsEnabled_IncludesAdvancedInsightSections()
    {
        var month = new DateTime(2020, 1, 1);
        var budget = CreateBudget(19, month) with
        {
            PeriodEndDate = month.AddMonths(1).AddDays(-1)
        };
        var budgetItem = CreateIncomeBudgetItem(budget) with
        {
            Id = 31,
            Name = "Household",
            IsSystemGenerated = false,
            Amount = 1_000m,
            SpentAmount = 800m
        };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _userSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new FinancialSettings(
                true,
                true,
                SpendingAnalysisPeriod.PreviousMonth,
                new BudgetReportContentSettings(
                    includeTransactionsBreakdown: false,
                    includeSavingsBreakdown: false,
                    includeAiInsights: true)));
        _featureAvailability.IsEnabledAsync(
                FeatureNames.AdvancedBudgetReports,
                Arg.Any<CancellationToken>())
            .Returns(true);
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([budgetItem]);
        _budgetService.GetBudgetItemTransactionsAsync(
                budgetItem.Id,
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<BudgetTransaction>());
        BudgetAnalysisInput? analysisInput = null;
        _budgetAnalysisAgent.AnalyzeAsync(
                Arg.Do<BudgetAnalysisInput>(input => analysisInput = input),
                Arg.Any<CancellationToken>())
            .Returns(new BudgetAnalysisInsight(
                [new BudgetAnalysisNarrative("Executive insight", "Executive detail")],
                [new BudgetAnalysisNarrative("Key insight", "Key detail")],
                [new BudgetAnalysisNarrative("Spending insight", "Spending detail")],
                "Performance interpretation",
                "Comparison summary",
                "Daily pattern interpretation",
                [new BudgetAnalysisNarrative("Recommendation", "Recommendation detail")],
                "Next period focus"));

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text));
        Assert.Multiple(() =>
        {
            Assert.That(reportText, Does.Contain("Executive insight"));
            Assert.That(reportText, Does.Contain("Key insights"));
            Assert.That(reportText, Does.Contain("Recommendations"));
            Assert.That(reportText, Does.Contain("Next period focus"));
            Assert.That(analysisInput, Is.Not.Null);
            Assert.That(analysisInput!.PreviousPeriods, Is.Empty);
            Assert.That(analysisInput.SavingsDataAvailable, Is.False);
            Assert.That(analysisInput.SavingsGoals, Is.Empty);
        });
        await _budgetAnalysisAgent.Received(1).AnalyzeAsync(
            Arg.Any<BudgetAnalysisInput>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithSavingsAccountMovements_AddsAccountHealthPageBeforeTransactionAppendix()
    {
        var month = new DateTime(2025, 8, 1);
        var budget = CreateBudget(12, month) with
        {
            PeriodEndDate = month.AddMonths(1).AddDays(-1)
        };
        var budgetItem = CreateIncomeBudgetItem(budget) with
        {
            Id = 21,
            Name = "Household",
            IsSystemGenerated = false,
            Amount = 1_000m,
            SpentAmount = 800m
        };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _userSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new FinancialSettings(
                true,
                true,
                SpendingAnalysisPeriod.PreviousMonth,
                savingsContributionPeriod: SavingsContributionPeriod.SixMonths));
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns([budgetItem]);
        _budgetService.GetBudgetItemTransactionsAsync(
                budgetItem.Id,
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new BudgetTransaction(
                    "Discovery",
                    new DateTime(2025, 8, 15),
                    "Household purchase",
                    "Household",
                    800m)
            ]);
        _savingsService.GetSavingsAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new SavingsAccountInfo(
                    "Discovery",
                    "1001",
                    "Savings",
                    "December Holiday Savings",
                    "December Holiday Savings",
                    14_350m),
                new SavingsAccountInfo(
                    "Discovery",
                    "1002",
                    "Savings",
                    "Emergency Fund",
                    "Emergency Fund",
                    2_200m)
            ]);
        _savingsService.GetAccountMovementsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new SavingsAccountMovement(
                    "1001",
                    "December Holiday Savings",
                    new DateTime(2025, 2, 5),
                    900m,
                    null,
                    null,
                    900m),
                new SavingsAccountMovement(
                    "1001",
                    "December Holiday Savings",
                    new DateTime(2025, 3, 5),
                    null,
                    300m,
                    null,
                    600m),
                new SavingsAccountMovement(
                    "1001",
                    "December Holiday Savings",
                    new DateTime(2025, 7, 5),
                    1_200m,
                    null,
                    null,
                    1_800m),
                new SavingsAccountMovement(
                    "1002",
                    "Emergency Fund",
                    new DateTime(2025, 8, 8),
                    400m,
                    null,
                    null,
                    2_200m)
            ]);
        _savingsService.GetGoalsAsOfAsync(
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new SavingsGoal(
                    1,
                    "1001",
                    "December Holiday Savings",
                    "December Holiday Savings",
                    "In progress",
                    10_000m,
                    1_200m,
                    0m,
                    null,
                    0m,
                    false,
                    new DateTime(2025, 1, 1),
                    null,
                    new DateTime(2025, 1, 1),
                    new DateTime(2025, 12, 1),
                    Array.Empty<SavingsTarget>()),
                new SavingsGoal(
                    2,
                    "1002",
                    "Emergency Fund",
                    "Emergency Fund",
                    "In progress",
                    5_000m,
                    600m,
                    0m,
                    null,
                    0m,
                    false,
                    new DateTime(2025, 1, 1),
                    null,
                    new DateTime(2025, 1, 1),
                    new DateTime(2025, 12, 1),
                    Array.Empty<SavingsTarget>()),
                new SavingsGoal(
                    3,
                    "1001",
                    "December Holiday Savings",
                    "Future holiday goal",
                    "In progress",
                    20_000m,
                    0m,
                    0m,
                    null,
                    0m,
                    false,
                    new DateTime(2024, 1, 1),
                    null,
                    new DateTime(2025, 9, 1),
                    new DateTime(2025, 12, 1),
                    Array.Empty<SavingsTarget>()),
                new SavingsGoal(
                    4,
                    "1002",
                    "Emergency Fund",
                    "Expired emergency goal",
                    "In progress",
                    3_000m,
                    0m,
                    0m,
                    null,
                    0m,
                    false,
                    new DateTime(2024, 1, 1),
                    null,
                    new DateTime(2025, 1, 1),
                    new DateTime(2025, 6, 1),
                    Array.Empty<SavingsTarget>())
            ]);

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync($"budget-{budget.Id}-{budget.Month:yyyy-MM}");

        using var document = PdfDocument.Open(generatedPdf!);
        var pages = document.GetPages()
            .Select(page => page.Text.Replace('\u00A0', ' '))
            .ToList();
        var savingsPageIndex = pages.FindIndex(page => page.Contains("Savings account health"));
        var progressPageIndex = pages.FindIndex(page => page.Contains("Savings progress"));
        var appendixPageIndex = pages.FindIndex(page => page.Contains("Transaction appendix"));
        var currencyCulture = System.Globalization.CultureInfo.GetCultureInfo("en-ZA");
        Assert.Multiple(() =>
        {
            Assert.That(savingsPageIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(progressPageIndex, Is.GreaterThan(savingsPageIndex));
            Assert.That(appendixPageIndex, Is.GreaterThan(savingsPageIndex));
            Assert.That(appendixPageIndex, Is.GreaterThan(progressPageIndex));
            Assert.That(pages[savingsPageIndex], Does.Contain("Overall savings movement"));
            Assert.That(pages[savingsPageIndex], Does.Contain("Account health trend"));
            Assert.That(pages[savingsPageIndex], Does.Contain("Mar 2025"));
            Assert.That(pages[savingsPageIndex], Does.Contain("Aug 2025"));
            Assert.That(pages[savingsPageIndex], Does.Contain("Savings position"));
            Assert.That(
                pages[savingsPageIndex].Split("Emergency Fund", StringSplitOptions.None).Length - 1,
                Is.GreaterThanOrEqualTo(2),
                "Savings accounts must remain in both the health trend and savings-position chart.");
            var reportBalance = 4_000m.ToString("C", currencyCulture).Replace('\u00A0', ' ');
            Assert.That(
                pages[savingsPageIndex].Split(reportBalance, StringSplitOptions.None).Length - 1,
                Is.GreaterThanOrEqualTo(2),
                "The total card and final overall-health point must use the same report-period balance.");
            Assert.That(pages[savingsPageIndex], Does.Not.Contain(
                16_550m.ToString("C", currencyCulture).Replace('\u00A0', ' ')),
                "Current balances must not leak into a historical report.");
            Assert.That(pages[progressPageIndex], Does.Contain("Goal progress"));
            Assert.That(pages[progressPageIndex], Does.Contain("Savings target"));
            Assert.That(pages[progressPageIndex], Does.Contain("Actual saved/invested"));
            Assert.That(pages[progressPageIndex], Does.Contain("Shortfall"));
            Assert.That(pages[progressPageIndex], Does.Contain("Goal achievement"));
            Assert.That(pages[progressPageIndex], Does.Contain("as at August 2025"));
            Assert.That(pages[progressPageIndex], Does.Contain("Savings allocation"));
            Assert.That(pages[progressPageIndex], Does.Contain("December Holiday Savings"));
            Assert.That(pages[progressPageIndex], Does.Contain("Emergency Fund"));
            Assert.That(pages[progressPageIndex], Does.Not.Contain("Future holiday goal"));
            Assert.That(pages[progressPageIndex], Does.Not.Contain("Expired emergency goal"));
            Assert.That(pages[progressPageIndex], Does.Contain(
                1_800m.ToString("C", currencyCulture).Replace('\u00A0', ' ')));
        });
        await _savingsService.Received(1).GetSavingsAccountsAsync(Arg.Any<CancellationToken>());
        await _savingsService.Received(1).GetAccountMovementsAsync(Arg.Any<CancellationToken>());
        await _savingsService.Received(1).GetGoalsAsOfAsync(
            new DateTime(2025, 8, 31),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GenerateDeliverableAsync_WithThreeMonthComparison_IncludesThreePreviousPeriods()
    {
        var currentMonth = new DateTime(2025, 9, 1);
        var budgets = Enumerable.Range(0, 5)
            .Select(index => CreateBudget(index + 1, currentMonth.AddMonths(index - 4)))
            .ToList();
        var currentBudget = budgets[^1];
        var budgetItems = budgets
            .Take(4)
            .Select((budget, index) => CreateIncomeBudgetItem(budget) with
            {
                Id = 100 + index,
                Name = "Household",
                IsSystemGenerated = false,
                Amount = 1_000m + index * 100m,
                SpentAmount = 800m + index * 100m
            })
            .ToList();
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _userSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new FinancialSettings(true, true, SpendingAnalysisPeriod.ThreeMonths));
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(budgets);
        _budgetService.GetBudgetItemsAsync(Arg.Any<CancellationToken>())
            .Returns(budgetItems);
        foreach (var budgetItem in budgetItems)
        {
            _budgetService.GetBudgetItemTransactionsAsync(
                    budgetItem.Id,
                    Arg.Any<CancellationToken>())
                .Returns(
                [
                    new BudgetTransaction(
                        "Discovery",
                        budgetItem.BudgetMonth!.Value.AddDays(10),
                        "Purchase",
                        "Household",
                        budgetItem.SpentAmount,
                        IsMoneyIn: false)
                ]);
        }

        byte[]? generatedPdf = null;
        _documentService.ProtectGeneratedAsync(
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var stream = callInfo.ArgAt<Stream>(0);
                using var content = new MemoryStream();
                stream.CopyTo(content);
                generatedPdf = content.ToArray();
                return new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                    generatedPdf,
                    "application/pdf",
                    "report.pdf");
            });

        await _service.GenerateDeliverableAsync(
            $"budget-{currentBudget.Id}-{currentBudget.Month:yyyy-MM}");

        using var document = PdfDocument.Open(generatedPdf!);
        var reportText = string.Join('\n', document.GetPages().Select(page => page.Text));
        Assert.Multiple(() =>
        {
            Assert.That(reportText, Does.Contain("June 2025"));
            Assert.That(reportText, Does.Contain("July 2025"));
            Assert.That(reportText, Does.Contain("August 2025"));
            Assert.That(reportText, Does.Contain("September 2025"));
            Assert.That(reportText, Does.Not.Contain("May 2025"));
            Assert.That(reportText, Does.Contain("previous 3 months"));
        });
    }

    [Test]
    public async Task GenerateFinalizedAsync_ReturnsPreviouslyStoredDocument()
    {
        _featureAvailability.IsEnabledAsync(FeatureNames.PersistBudgetReportDocuments, Arg.Any<CancellationToken>())
            .Returns(true);
        var budget = CreateBudget(7, DateTime.Today.AddMonths(-1)) with { IsFinalized = true };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _documentService.GetByStorageKeyAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(new KMLabs.ZakaInsights.Application.Models.DocumentDownload(
                [1, 2, 3],
                "application/pdf",
                "stored.pdf"));

        var result = await _service.GenerateFinalizedAsync(7);

        Assert.Multiple(() =>
        {
            Assert.That(result.FileName, Is.EqualTo("stored.pdf"));
            Assert.That(result.Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
        });
        await _documentService.Received(1).GetByStorageKeyAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    private static Budget CreateBudget(
        int id,
        DateTime month,
        DateTime? periodEnd = null) =>
        new(
            id,
            1000m,
            25,
            month,
            month,
            true,
            false,
            month,
            month,
            periodEnd ?? month.AddMonths(1).AddDays(-1),
            800m,
            200m,
            3);

    private static BudgetItem CreateIncomeBudgetItem(Budget budget) =>
        new(
            10,
            "Other Income",
            "income",
            0m,
            true,
            false,
            false,
            false,
            null,
            null,
            null,
            null,
            budget.Id,
            budget.Month,
            budget.Amount,
            budget.AllocatedAmount,
            budget.AvailableAmount,
            budget.PeriodStartDate,
            budget.PeriodEndDate,
            734.26m,
            0m,
            1,
            new DateTime(2020, 1, 1),
            null,
            null,
            [],
            []);

    private static PaySlip CreatePaySlip(DateTime salaryMonth, decimal nettPay) =>
        new(
            1,
            "Sage",
            salaryMonth,
            35_000m,
            32_000m,
            2_000m,
            nettPay,
            new DateTime(2020, 1, 1),
            null,
            [],
            [],
            []);
}
