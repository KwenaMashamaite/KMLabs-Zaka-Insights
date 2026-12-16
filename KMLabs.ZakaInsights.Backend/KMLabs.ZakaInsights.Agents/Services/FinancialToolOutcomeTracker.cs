using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DTOs.Agent;
using System.Collections.Concurrent;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>
/// Tracks only outcome codes for one interactive request, never identifiers, amounts, or tool inputs.
/// </summary>
public sealed class FinancialToolOutcomeTracker
{
    private readonly ConcurrentDictionary<FinancialToolOutcomeCode, byte> _outcomes = new();

    /// <summary>Records a classified outcome without retaining customer data.</summary>
    /// <param name="outcome">The result code of the attempted lookup.</param>
    public void Record(FinancialToolOutcomeCode outcome)
    {
        _outcomes.TryAdd(outcome, 0);
    }

    /// <summary>
    /// Prevents summaries, metrics and navigations from presenting a blocked or partial lookup as complete.
    /// </summary>
    /// <param name="response">The agent's normal structured response.</param>
    /// <returns>The original answer when verified, otherwise a safe explanation and next step.</returns>
    public FinancialChatResponse Apply(FinancialChatResponse response)
    {
        var hasData = _outcomes.ContainsKey(FinancialToolOutcomeCode.Available);
        var notices = new List<string>();
        if (_outcomes.ContainsKey(FinancialToolOutcomeCode.AccessDenied))
        {
            notices.Add("Some requested records aren’t available to this account. Choose a scope you can access.");
        }

        if (_outcomes.ContainsKey(FinancialToolOutcomeCode.InvalidSelection))
        {
            notices.Add("A selected account, item or date range couldn’t be used. Check the selection and try again.");
        }

        if (_outcomes.ContainsKey(FinancialToolOutcomeCode.MissingData))
        {
            notices.Add("The requested imported data isn’t available for part of this question. Check your uploads or choose a period with data.");
        }

        if (_outcomes.ContainsKey(FinancialToolOutcomeCode.Unavailable))
        {
            notices.Add("Financial data couldn’t be checked right now. Please try again.");
        }

        if (notices.Count > 0)
        {
            return new FinancialChatResponse
            {
                Summary = hasData
                    ? "I found some records, but couldn’t verify the full answer."
                    : notices[0],
                Details = hasData ? notices : notices.Skip(1).ToArray()
            };
        }

        if (!hasData && _outcomes.ContainsKey(FinancialToolOutcomeCode.NoMatches))
        {
            return new FinancialChatResponse
            {
                Summary = "No records matched the selected filters. Check the date range or try a broader selection."
            };
        }

        return response;
    }
}
