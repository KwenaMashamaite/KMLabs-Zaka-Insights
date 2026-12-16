using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.AI;
using KMLabs.ZakaInsights.Agents.Tools;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialChatDiagnosticsTests
{
    [TestCase("0123456789abcdef0123456789abcdef", true)]
    [TestCase("00000000000000000000000000000000", false)]
    [TestCase("0123456789ABCDEF0123456789ABCDEF", false)]
    [TestCase("customer@example.com", false)]
    [TestCase("0123456789abcdef0123456789abcdef\n", false)]
    public void ReferenceIsBoundedAndSafe(string value, bool valid)
    {
        Assert.That(FinancialChatDiagnostics.IsReference(value), Is.EqualTo(valid));
    }

    [Test]
    public void FailureUsesFreshServerReferenceAndDropsUnsafeOperationAndModelValues()
    {
        var logger = new CaptureLogger();
        using var request = FinancialChatDiagnostics.BeginRequest("secret@example.com", out var reference);
        using var span = FinancialChatDiagnostics.Start("test");
        FinancialChatDiagnostics.Record(logger, span, "prompt with bank details", "failed", 10,
            "OpenAI", "an@email.example");
        Assert.Multiple(() =>
        {
            Assert.That(FinancialChatDiagnostics.IsReference(reference), Is.True);
            Assert.That(logger.Last, Does.Contain(reference).And.Contain("failed").And.Contain("OpenAI"));
            Assert.That(logger.Last, Does.Not.Contain("prompt").And.Not.Contain("@example").And.Not.Contain("@email"));
        });
    }

    [Test]
    public void ActualDeniedToolDoesNotLogItsInputOrExceptionMessage()
    {
        var logger = new CaptureLogger();
        using var request = FinancialChatDiagnostics.BeginRequest(null, out var reference);
        static string Lookup(string input) => throw new UnauthorizedAccessException(input);
        var function = new DiagnosticFinancialFunction(AIFunctionFactory.Create((Func<string, string>)Lookup, "Lookup"), logger);
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await function.InvokeAsync(
            new AIFunctionArguments { ["input"] = "personal bank data" }));

        Assert.That(logger.Last, Does.Contain(reference).And.Contain("Lookup").And.Contain("denied")
            .And.Not.Contain("personal bank data"));
    }

    [Test]
    public void AFailingDiagnosticSinkDoesNotChangeTheRequestOutcome()
    {
        using var scope = FinancialChatDiagnostics.BeginRequest(null, out _);
        using var activity = FinancialChatDiagnostics.Start("test");
        Assert.DoesNotThrow(() => FinancialChatDiagnostics.Record(new CaptureLogger(fail: true),
            activity, "chat", "failed", 10));
    }

    private sealed class CaptureLogger(bool fail = false) : ILogger
    {
        public string? Last { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (fail) throw new InvalidOperationException("Exporter unavailable");
            Last = formatter(state, exception);
        }
    }
}
