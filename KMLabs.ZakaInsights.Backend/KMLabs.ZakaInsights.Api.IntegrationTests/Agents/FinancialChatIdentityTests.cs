using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

public sealed class FinancialChatIdentityTests
{
    [TestCase("Who are you?")]
    [TestCase(" What’s   your name?! ")]
    [TestCase("introduce yourself")]
    public void Create_DirectIdentityQuestion_ReturnsProductIdentity(string question)
    {
        Assert.That(FinancialChatIdentity.Current.DisplayName, Is.EqualTo("ZakaInsights"));
        Assert.That(FinancialChatIdentityReply.Create(question, false)?.Summary,
            Is.EqualTo($"I’m {FinancialChatIdentity.Current.DisplayName}, your financial assistant."));
    }

    [TestCase("Who are you?", true)]
    [TestCase("Who are you? Also show my budget.", false)]
    [TestCase("/web who are you?", false)]
    [TestCase("", false)]
    public void Create_NotStandaloneIdentityQuestion_DoesNotIntercept(string question, bool hasImages)
    {
        Assert.That(FinancialChatIdentityReply.Create(question, hasImages), Is.Null);
    }
}
