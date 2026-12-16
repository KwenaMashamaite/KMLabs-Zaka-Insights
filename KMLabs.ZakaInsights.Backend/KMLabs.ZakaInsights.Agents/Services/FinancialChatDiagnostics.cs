using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Correlates Financial Chat diagnostics without retaining customer inputs or outputs.</summary>
public static class FinancialChatDiagnostics
{
    /// <summary>The support-reference response header.</summary>
    public const string Header = "X-Zaka-Chat-Ref";
    /// <summary>The ActivitySource name used by optional OpenTelemetry collection.</summary>
    public const string SourceName = "KMLabs.ZakaInsights.FinancialChat";
    private static readonly ActivitySource Source = new(SourceName);
    private static readonly AsyncLocal<string?> Current = new();

    /// <summary>Accepts only a bounded nonzero lowercase hexadecimal reference.</summary>
    public static bool IsReference(string? value) => value is { Length: 32 } &&
        value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f') && value.Any(c => c != '0');

    /// <summary>Sets a generated server reference and buffers safe per-call correlation for the current request.</summary>
    public static IDisposable BeginRequest(string? clientReference, out string reference)
    {
        reference = ActivityTraceId.CreateRandom().ToHexString();
        var saved = Current.Value;
        Current.Value = reference;
        Activity.Current?.SetTag("zaka.chat.reference", reference);
        if (IsReference(clientReference)) Activity.Current?.SetTag("zaka.chat.client_reference", clientReference);
        return new RequestScope(saved);
    }

    /// <summary>Starts an optional diagnostic span; without a listener it is a no-op.</summary>
    public static DiagnosticSpan? Start(string operation)
    {
        try
        {
            var activity = Source.StartActivity(operation, ActivityKind.Internal);
            if (activity is null) return null;
            if (Current.Value is { } reference) activity.SetTag("zaka.chat.reference", reference);
            activity.SetTag("zaka.chat.origin", AgentRunContext.Current.ToString().ToLowerInvariant());
            return new DiagnosticSpan(activity);
        }
        catch
        {
            return null; // Diagnostic listeners cannot prevent a chat operation.
        }
    }

    /// <summary>Records bounded metadata only, keeping successes sampled and failures visible to support.</summary>
    public static void Record(ILogger? logger, DiagnosticSpan? scope, string operation, string outcome, long elapsedMs,
        string? provider = null, string? model = null)
    {
        try
        {
            RecordCore(logger, scope?.Activity, operation, outcome, elapsedMs, provider, model);
        }
        catch
        {
            // Logging and diagnostic listeners are auxiliary to chat.
        }
    }

    private static void RecordCore(ILogger? logger, Activity? span, string operation, string outcome, long elapsedMs,
        string? provider, string? model)
    {
        var reference = Current.Value;
        var safeOperation = Safe(operation);
        var safeProvider = Safe(provider);
        var safeModel = Safe(model);
        span?.SetTag("zaka.operation", safeOperation);
        span?.SetTag("zaka.outcome", outcome);
        span?.SetTag("gen_ai.provider.name", safeProvider);
        span?.SetTag("gen_ai.request.model", safeModel);
        if (outcome == "failed") span?.SetStatus(ActivityStatusCode.Error);
        if (logger is null || reference is null) return;
        if (outcome is "failed" or "denied")
        {
            logger.LogWarning("Financial Chat {Operation} {Outcome}. TraceReference={TraceReference} DurationMs={DurationMs} Provider={Provider} Model={Model}",
                safeOperation, outcome, reference, elapsedMs, safeProvider, safeModel);
        }
        else if (reference[0] == '0')
        {
            logger.LogInformation("Financial Chat {Operation} {Outcome}. TraceReference={TraceReference} DurationMs={DurationMs} Provider={Provider} Model={Model}",
                safeOperation, outcome, reference, elapsedMs, safeProvider, safeModel);
        }
    }

    private static string? Safe(string? value) => value is { Length: > 0 and <= 120 } &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') ? value : null;

    /// <summary>Owns an optional listener span and ignores handler failures at completion.</summary>
    public sealed class DiagnosticSpan : IDisposable
    {
        internal DiagnosticSpan(Activity activity) => Activity = activity;

        internal Activity Activity { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            try { Activity.Dispose(); } catch { /* Observability is fail-open. */ }
        }
    }

    private sealed class RequestScope(string? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
