using System.Text.Json;
using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialChatRecordDestinationTests
{
    [Test]
    public void ValidatesOnlyExactSupportedRecordShapes()
    {
        var month = new DateOnly(2026, 12, 1);
        Assert.Multiple(() =>
        {
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.BudgetPeriod, 7, Period: month).IsValid, Is.True);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.BudgetItem, 8, 7, month).IsValid, Is.True);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.Transaction, 12, Period: month, Provider: "Discovery").IsValid, Is.True);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.SavingsGoal, 21).IsValid, Is.True);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.SavingsTarget, 22, 21).IsValid, Is.True);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.BudgetItem, 8, Period: month).IsValid, Is.False);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.Transaction, 12, Period: month, Provider: "Unknown").IsValid, Is.False);
            Assert.That(new FinancialChatRecordDestination(FinancialChatRecordKind.SavingsTarget, 0, 21).IsValid, Is.False);
            Assert.That(new FinancialChatRecordDestination((FinancialChatRecordKind)100, 5, Period: month).IsValid, Is.False);
        });
    }

    [Test]
    public void SavedAssistantTranscriptPreservesExactDestinationWithoutUrlOrModelText()
    {
        var expected = new FinancialChatRecordDestination(FinancialChatRecordKind.SavingsTarget, 22, 21);
        var entry = new AgentChatHistoryMessage
        {
            Response = new FinancialChatResponse { Summary = "Change applied.", WriteDestinations = [expected] }
        };

        var json = JsonSerializer.Serialize(entry, JsonSerializerOptions.Web);
        var reopened = JsonSerializer.Deserialize<AgentChatHistoryMessage>(json, JsonSerializerOptions.Web);

        Assert.Multiple(() =>
        {
            Assert.That(reopened?.IsUser, Is.False);
            Assert.That(reopened?.Response?.WriteDestinations, Is.EqualTo(new[] { expected }));
            Assert.That(json, Does.Not.Contain("\"isValid\"").And.Not.Contain("\"url\""));
        });
    }
}
