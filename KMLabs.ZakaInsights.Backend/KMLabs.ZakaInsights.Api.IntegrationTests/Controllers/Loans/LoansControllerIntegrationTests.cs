using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class LoansControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private static readonly ZInLoanOverview LoanOverview = new(
        18_420.50m,
        [
            new ZInLoanCategoryBreakdown(
                "credit-cards",
                "Credit cards",
                18_420.50m,
                100m)
        ]);

    private static readonly ZInCreditCardOverview Overview = new(
        65_000m,
        18_420.50m,
        46_579.50m,
        18_420.50m / 65_000m * 100m,
        [
            new ZInCreditCard(
                "capitec",
                "Capitec Bank",
                "Global One Credit",
                "•••• 8467",
                25_000m,
                6_250m,
                18_750m,
                25m,
                new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc)),
            new ZInCreditCard(
                "discovery",
                "Discovery Bank",
                "Gold Credit Card",
                "•••• 2914",
                40_000m,
                12_170.50m,
                27_829.50m,
                30.42625m,
                new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc))
        ]);

    [SetUp]
    public void ConfigureLoans()
    {
        Factory.LoanService
            .GetOverviewAsync(Arg.Any<CancellationToken>())
            .Returns(LoanOverview);
        Factory.LoanService
            .GetCreditCardOverviewAsync(Arg.Any<CancellationToken>())
            .Returns(Overview);
    }

    [Test]
    public async Task GetOverview_Authenticated_ReturnsCompleteOverviewEnvelope()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/loans");

        using var response = await Client.SendAsync(request);
        var body = await ReadAsync<ZInLoanOverview>(response);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Loan overview retrieved successfully."));
            Assert.That(body.Data, Is.Not.Null);
            Assert.That(body.Data!.TotalDebt, Is.EqualTo(18_420.50m));
            Assert.That(body.Data.Categories, Has.Count.EqualTo(1));
            Assert.That(body.Data.Categories[0], Is.EqualTo(LoanOverview.Categories[0]));
        });
        await Factory.LoanService.Received(1)
            .GetOverviewAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetOverview_Unauthenticated_ReturnsUnauthorizedWithoutCallingService()
    {
        using var response = await Client.GetAsync("/api/loans");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        await Factory.LoanService.DidNotReceive()
            .GetOverviewAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCreditCards_Authenticated_ReturnsCompleteOverviewEnvelope()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/loans/credit-cards");

        using var response = await Client.SendAsync(request);
        var body = await ReadAsync<ZInCreditCardOverview>(response);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Credit-card information retrieved successfully."));
            Assert.That(body.Data, Is.Not.Null);
            Assert.That(body.Data!.CombinedCreditLimit, Is.EqualTo(65_000m));
            Assert.That(body.Data.TotalOwed, Is.EqualTo(18_420.50m));
            Assert.That(body.Data.AvailableCredit, Is.EqualTo(46_579.50m));
            Assert.That(body.Data.OverallUtilizationPercent, Is.EqualTo(Overview.OverallUtilizationPercent));
            Assert.That(body.Data.CreditCards, Has.Count.EqualTo(2));
            Assert.That(body.Data.CreditCards[0], Is.EqualTo(Overview.CreditCards[0]));
            Assert.That(body.Data.CreditCards[1], Is.EqualTo(Overview.CreditCards[1]));
        });
        await Factory.LoanService.Received(1)
            .GetCreditCardOverviewAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetCreditCards_Unauthenticated_ReturnsUnauthorizedWithoutCallingService()
    {
        using var response = await Client.GetAsync("/api/loans/credit-cards");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        await Factory.LoanService.DidNotReceive()
            .GetCreditCardOverviewAsync(Arg.Any<CancellationToken>());
    }
}
