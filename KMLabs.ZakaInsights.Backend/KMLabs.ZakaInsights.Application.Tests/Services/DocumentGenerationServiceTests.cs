using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DocumentGenerationServiceTests
{
    private IBudgetService _budgetService = null!;
    private IUserSettingsService _userSettingsService = null!;
    private IDocumentService _documentService = null!;
    private IFeatureAvailabilityService _featureAvailability = null!;
    private DocumentGenerationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _budgetService = Substitute.For<IBudgetService>();
        _userSettingsService = Substitute.For<IUserSettingsService>();
        _documentService = Substitute.For<IDocumentService>();
        _featureAvailability = Substitute.For<IFeatureAvailabilityService>();
        _service = new DocumentGenerationService(
            _budgetService,
            Substitute.For<ISalaryService>(),
            _userSettingsService,
            _documentService,
            Substitute.For<IBudgetAnalysisAgent>(),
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
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var budget = CreateBudget(8, currentMonth) with { IsFinalized = true };
        _userSettingsService.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        _documentService.GetByStorageKeyAsync(
                Arg.Any<string>(),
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
    public void GenerateAsync_WhenAdvancedReportsAreDisabled_Throws()
    {
        _featureAvailability
            .IsEnabledAsync(FeatureNames.AdvancedBudgetReports, Arg.Any<CancellationToken>())
            .Returns(false);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GenerateAsync("document-id", BudgetReportType.Advanced));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Advanced budget reports are not currently available."));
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
    public async Task GenerateFinalizedAsync_ReturnsPreviouslyStoredDocument()
    {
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
}
