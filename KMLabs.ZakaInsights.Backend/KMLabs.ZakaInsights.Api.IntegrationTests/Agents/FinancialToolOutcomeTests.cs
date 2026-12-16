using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Data.Common;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>Exercises the financial tool outcome contract without using live financial data.</summary>
public sealed class FinancialToolOutcomeTests
{
    [TestCase("[]", "noMatches", "No records matched")]
    [TestCase("No data found for the supplied filter.", "noMatches", "No records matched")]
    [TestCase("No imported payslip found for the requested month.", "missingData", "imported data")]
    [TestCase("null", "missingData", "imported data")]
    [TestCase("Internal diagnostics should not go to the model", "unavailable", "couldn’t be checked")]
    public async Task ReadAsync_EmptyMissingOrInvalidPayload_NeverProducesZero(
        string payload,
        string expectedStatus,
        string expectedSummary)
    {
        var tracker = new FinancialToolOutcomeTracker();
        var adapter = new FinancialToolOutcomeAdapter(tracker, NullLogger<FinancialToolOutcomeAdapter>.Instance);
        var result = await adapter.ReadAsync(
            Returning(payload), new AIFunctionArguments(), CancellationToken.None);
        var safe = tracker.Apply(new FinancialChatResponse { Summary = "The balance is R0." });

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(expectedStatus));
            Assert.That(result.Data, Is.Null);
            Assert.That(safe.Summary, Does.Contain(expectedSummary).And.Not.Contain("R0"));
            Assert.That(safe.Metrics, Is.Empty);
        });
    }

    [Test]
    public async Task ReadAsync_AccessDeniedAndInvalidSelection_ReturnOnlySafeOutcomeCodes()
    {
        var tracker = new FinancialToolOutcomeTracker();
        var adapter = new FinancialToolOutcomeAdapter(tracker, NullLogger<FinancialToolOutcomeAdapter>.Instance);
        var denied = await adapter.ReadAsync(
            Throwing(new UnauthorizedAccessException("restricted record 123")),
            new AIFunctionArguments(), CancellationToken.None);
        var invalid = await adapter.ReadAsync(
            Throwing(new ArgumentOutOfRangeException("private selection")),
            new AIFunctionArguments(), CancellationToken.None);
        var safe = tracker.Apply(new FinancialChatResponse { Summary = "Raw internal data" });

        Assert.Multiple(() =>
        {
            Assert.That(denied.Status, Is.EqualTo("accessDenied"));
            Assert.That(invalid.Status, Is.EqualTo("invalidSelection"));
            Assert.That(denied.Data, Is.Null);
            Assert.That(invalid.Data, Is.Null);
            Assert.That(JsonSerializer.Serialize(safe), Does.Not.Contain("123").And.Not.Contain("private selection"));
            Assert.That(safe.Summary, Does.Contain("Choose a scope"));
            Assert.That(safe.Details.Any(detail => detail.Contains("date range", StringComparison.Ordinal)), Is.True);
        });
    }

    [Test]
    public async Task ReadAsync_PartialDatabaseFailure_PreservesToolFactsButSuppressesUnverifiedTotal()
    {
        var tracker = new FinancialToolOutcomeTracker();
        var adapter = new FinancialToolOutcomeAdapter(tracker, NullLogger<FinancialToolOutcomeAdapter>.Instance);
        var available = await adapter.ReadAsync(
            Returning("[{\"amount\":123.45,\"currency\":\"ZAR\"}]"), new AIFunctionArguments(), CancellationToken.None);
        var unavailable = await adapter.ReadAsync(
            Throwing(new InvalidOperationException("private SQL/table", Substitute.For<DbException>())),
            new AIFunctionArguments(), CancellationToken.None);
        var provisional = new FinancialChatResponse
        {
            Summary = "The total is R123.45.",
            Metrics = [new FinancialChatMetric { Label = "Total", Value = "R123.45" }]
        };
        var safe = tracker.Apply(provisional);

        Assert.Multiple(() =>
        {
            Assert.That(available.Status, Is.EqualTo("available"));
            Assert.That(available.Data?.EnumerateArray().First().GetProperty("amount").GetDecimal(), Is.EqualTo(123.45m));
            Assert.That(unavailable.Status, Is.EqualTo("unavailable"));
            Assert.That(unavailable.Data, Is.Null);
            Assert.That(safe.Summary, Does.Contain("couldn’t verify the full answer"));
            Assert.That(safe.Details.Single(), Does.Contain("try again").And.Not.Contain("SQL"));
            Assert.That(safe.Metrics, Is.Empty);
        });
    }

    [Test]
    public async Task ReadAsync_SuccessfulLookup_RetainsStructuredAnswerAndCancellationIsNotMissingData()
    {
        var tracker = new FinancialToolOutcomeTracker();
        var adapter = new FinancialToolOutcomeAdapter(tracker, NullLogger<FinancialToolOutcomeAdapter>.Instance);
        var result = await adapter.ReadAsync(Returning("{\"amount\":120}"), new AIFunctionArguments(), CancellationToken.None);
        var original = new FinancialChatResponse { Summary = "R120." };
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () =>
            await adapter.ReadAsync(Returning("[]"), new AIFunctionArguments(), source.Token));
        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo("available"));
            Assert.That(result.Data?.GetProperty("amount").GetInt32(), Is.EqualTo(120));
            Assert.That(tracker.Apply(original), Is.SameAs(original));
        });
    }

    private static AIFunction Returning(string data)
    {
        return AIFunctionFactory.Create(() => data, "GetSampleFinancialData");
    }

    private static AIFunction Throwing(Exception error)
    {
        return AIFunctionFactory.Create(() => Task.FromException<string>(error), "FailSampleFinancialRead");
    }
}
