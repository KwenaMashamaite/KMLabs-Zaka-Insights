using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.Configuration;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

public sealed class FinancialChatIdentityTests
{
    [TestCase("Who are you?", "Mashankura")]
    [TestCase(" What’s   your name?! ", "Alternative Name")]
    [TestCase("introduce yourself", "Mashankura")]
    public void Create_DirectIdentityQuestion_UsesConfiguredName(string question, string name)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Agent:AssistantName"] = name
        }).Build();
        var options = new AgentOptions();
        configuration.GetSection(AgentOptions.SectionName).Bind(options);
        var identity = options.GetAssistantIdentity();

        Assert.That(identity.DisplayName, Is.EqualTo(name));
        Assert.That(FinancialChatIdentityReply.Create(question, false, identity)?.Summary,
            Is.EqualTo($"I’m {name}, your financial assistant."));
    }

    [TestCase(null)]
    [TestCase("  ")]
    [TestCase("invalid\nname")]
    public void GetAssistantIdentity_NoValidNameConfigured_UsesProductName(string? name)
    {
        Assert.That(new AgentOptions { AssistantName = name }.GetAssistantIdentity().DisplayName,
            Is.EqualTo(FinancialChatIdentity.ProductName));
    }

    [TestCase("Who are you?", true)]
    [TestCase("Who are you? Also show my budget.", false)]
    [TestCase("/web who are you?", false)]
    [TestCase("", false)]
    public void Create_NotStandaloneIdentityQuestion_DoesNotIntercept(string question, bool hasImages)
    {
        Assert.That(FinancialChatIdentityReply.Create(question, hasImages, new AgentOptions().GetAssistantIdentity()), Is.Null);
    }
}
