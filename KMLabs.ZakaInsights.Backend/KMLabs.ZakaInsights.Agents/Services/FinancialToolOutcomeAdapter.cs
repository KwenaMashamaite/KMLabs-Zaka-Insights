using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>
/// Bridges existing financial read functions to safe, structured outcomes for interactive chat.
/// </summary>
public sealed class FinancialToolOutcomeAdapter
{
    private readonly FinancialToolOutcomeTracker _tracker;
    private readonly ILogger<FinancialToolOutcomeAdapter> _logger;

    /// <summary>Creates the adapter for the current assistant run.</summary>
    /// <param name="tracker">Tracks outcome categories without retaining payloads.</param>
    /// <param name="logger">Records sanitized failure categories.</param>
    public FinancialToolOutcomeAdapter(
        FinancialToolOutcomeTracker tracker,
        ILogger<FinancialToolOutcomeAdapter> logger)
    {
        _tracker = tracker;
        _logger = logger;
    }

    /// <summary>Invokes one existing read function and classifies its result.</summary>
    /// <param name="tool">The financial read tool selected by the specialist.</param>
    /// <param name="arguments">The original arguments, passed through without logging.</param>
    /// <param name="ct">Stops invocation when the request is cancelled.</param>
    /// <returns>An allowed result with verified data, or a payload-free outcome.</returns>
    public async ValueTask<FinancialToolOutcome> ReadAsync(
        AIFunction tool,
        AIFunctionArguments arguments,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            var result = await tool.InvokeAsync(arguments, ct);
            ct.ThrowIfCancellationRequested();
            return FromValue(result);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var code = Classify(ex);
            _logger.LogWarning("Financial tool read did not complete. Outcome={Outcome}", code);
            return Build(code);
        }
    }

    private FinancialToolOutcome FromValue(object? result)
    {
        if (result is null)
        {
            return Build(FinancialToolOutcomeCode.MissingData);
        }

        var json = result is JsonElement element ? element : JsonSerializer.SerializeToElement(result);
        if (json.ValueKind == JsonValueKind.String)
        {
            var text = json.GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                return Build(FinancialToolOutcomeCode.Unavailable);
            }

            // Convert only the fixed, existing provider messages. Arbitrary strings never
            // become diagnostics or instructions. Other financial read payloads are JSON.
            switch (text)
            {
                case "No data found for the supplied filter.":
                    return Build(FinancialToolOutcomeCode.NoMatches);
                case "No imported payslips found.":
                case "No imported payslip found for the requested month.":
                case "No imported credit card data found.":
                case "No imported petrol card data found.":
                    return Build(FinancialToolOutcomeCode.MissingData);
            }

            using var parsed = JsonDocument.Parse(text);
            json = parsed.RootElement.Clone();
        }

        return json.ValueKind switch
        {
            JsonValueKind.Null => Build(FinancialToolOutcomeCode.MissingData),
            JsonValueKind.Array when json.GetArrayLength() == 0 => Build(FinancialToolOutcomeCode.NoMatches),
            JsonValueKind.Array or JsonValueKind.Object => Build(FinancialToolOutcomeCode.Available, json),
            _ => Build(FinancialToolOutcomeCode.Unavailable)
        };
    }

    private static FinancialToolOutcomeCode Classify(Exception failure)
    {
        for (Exception? current = failure; current is not null; current = current.InnerException)
        {
            if (current is DbException or TimeoutException or HttpRequestException)
            {
                return FinancialToolOutcomeCode.Unavailable;
            }

            if (current is UnauthorizedAccessException)
            {
                return FinancialToolOutcomeCode.AccessDenied;
            }

            if (current is ValidationException or ArgumentException or KeyNotFoundException or FormatException)
            {
                return FinancialToolOutcomeCode.InvalidSelection;
            }
        }

        return FinancialToolOutcomeCode.Unavailable;
    }

    private FinancialToolOutcome Build(FinancialToolOutcomeCode code, JsonElement? data = null)
    {
        _tracker.Record(code);
        return new FinancialToolOutcome(JsonNamingPolicy.CamelCase.ConvertName(code.ToString()), data);
    }
}
