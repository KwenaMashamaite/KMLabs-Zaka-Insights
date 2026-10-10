using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialToolProviderTests
{
    [Test]
    public void LoanTools_Registered_DescribeCompleteLoanAndCreditCardData()
    {
        var provider = new LoanToolProvider(
            Substitute.For<ILoanService>(),
            NullLogger<LoanToolProvider>.Instance);

        var tools = provider.GetTools();

        Assert.Multiple(() =>
        {
            Assert.That(tools, Has.Count.EqualTo(2));
            Assert.That(tools.Any(tool => tool.Description.Contains("debt overview", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("credit limit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("available credit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("utilization", StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [Test]
    public void FinancialDataTools_Registered_ExposeReadOperations()
    {
        Assert.That(
            new FinancialDataToolProvider(Substitute.For<IFinancialDataService>()).GetTools(),
            Has.Count.EqualTo(7));
    }

    [Test]
    public void CategorizationTools_Registered_ExposeReadOperations()
    {
        Assert.That(
            new CategorizationToolProvider(
                Substitute.For<ITransactionCategorizationService>(),
                Substitute.For<ICustomTransactionCategoryService>()).GetTools(),
            Has.Count.EqualTo(4));
    }

    [Test]
    public void BudgetTools_Registered_ExposeReadOperations()
    {
        Assert.That(new BudgetToolProvider(Substitute.For<IBudgetService>()).GetTools(), Has.Count.EqualTo(6));
    }

    [Test]
    public void SavingsTools_Registered_ExposeReadOperations()
    {
        Assert.That(new SavingsToolProvider(Substitute.For<ISavingsService>()).GetTools(), Has.Count.EqualTo(6));
    }

    [Test]
    public void SalaryTools_Registered_ExposeReadOperations()
    {
        Assert.That(new SalaryToolProvider(Substitute.For<ISalaryService>()).GetTools(), Has.Count.EqualTo(2));
    }

    [Test]
    public void BenefitsTools_Registered_ExposeReadOperations()
    {
        Assert.That(new BenefitsToolProvider(Substitute.For<IBenefitsService>()).GetTools(), Has.Count.EqualTo(1));
    }

    [Test]
    public void ReportTools_Registered_ExposeReadOperations()
    {
        Assert.That(new ReportsToolProvider(Substitute.For<IReportsService>()).GetTools(), Has.Count.EqualTo(1));
    }
}
