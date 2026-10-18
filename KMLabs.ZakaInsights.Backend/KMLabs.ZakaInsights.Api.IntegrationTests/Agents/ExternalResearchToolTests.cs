using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

public sealed class ExternalResearchToolTests
{
    [Test]
    public void Create_ResearchFunction_DoesNotExposeGeographicSelection()
    {
        var tool = CreateTool().Create();
        var schema = tool.JsonSchema.GetRawText();

        Assert.Multiple(() =>
        {
            Assert.That(schema, Does.Contain("researchQuestion"));
            Assert.That(schema, Does.Contain("topic"));
            Assert.That(schema, Does.Contain("comparisonContext"));
            Assert.That(schema, Does.Not.Contain("countryOrRegion"));
        });
    }

    [Test]
    public async Task Invoke_MissingComparisonContext_RejectsResearch()
    {
        var tool = CreateTool().Create();

        var result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["researchQuestion"] = "What is the market salary?",
            ["topic"] = ExternalResearchTopic.SalaryBenchmark,
            ["comparisonContext"] = string.Empty
        });

        Assert.That(
            result?.ToString(),
            Is.EqualTo(
                "Research was not performed because the comparison details required for a reliable result are missing. Ask one focused clarifying question before trying again."));
    }

    private static ExternalResearchTool CreateTool()
    {
        var factory = new ExternalResearchAgentFactory(
            Substitute.For<IAgentChatClientFactory>(),
            NullLoggerFactory.Instance,
            Substitute.For<IServiceProvider>());
        var options = Microsoft.Extensions.Options.Options.Create(new ExternalResearchOptions
        {
            Market = "South Africa",
            CurrencyCode = "ZAR"
        });

        return new ExternalResearchTool(factory, options);
    }
}
