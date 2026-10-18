using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>
/// Exposes geographically scoped public financial research to the customer-facing coordinator.
/// </summary>
public sealed class ExternalResearchTool
{
    private static readonly string[] MissingValueMarkers =
    [
        "unknown",
        "unspecified",
        "not specified",
        "not provided",
        "n/a"
    ];

    private readonly ExternalResearchAgentFactory _agentFactory;
    private readonly ExternalResearchOptions _options;

    /// <summary>
    /// Creates the external-research tool adapter.
    /// </summary>
    /// <param name="agentFactory">The factory that creates the isolated public-information specialist.</param>
    /// <param name="options">The configured market and currency enforced for all research.</param>
    public ExternalResearchTool(
        ExternalResearchAgentFactory agentFactory,
        IOptions<ExternalResearchOptions> options)
    {
        _agentFactory = agentFactory;
        _options = options.Value;
    }

    /// <summary>
    /// Creates the constrained coordinator tool used to invoke external financial research.
    /// </summary>
    /// <returns>A function with required geographic, topic, and comparison context.</returns>
    public AIFunction Create()
    {
        return AIFunctionFactory.Create(ResearchExternalEvidenceAsync, "ResearchExternalEvidence");
    }

    [Description("Researches current public financial evidence for the configured customer market. Use only for salary benchmarks, cost of living, employment markets, economic indicators, financial rates, or financial regulations relevant to the user's finances. This is not a general-purpose web search tool.")]
    private async Task<string> ResearchExternalEvidenceAsync(
        [Description("The precise public financial question to research.")] string researchQuestion,
        [Description("The supported financial research subject.")] ExternalResearchTopic topic,
        [Description("The relevant non-sensitive comparison context explicitly supplied by the user, such as occupation, experience, industry, compensation basis, requested period, or city when relevant.")] string comparisonContext,
        CancellationToken cancellationToken = default)
    {
        if (IsMissing(researchQuestion) || IsMissing(comparisonContext))
        {
            return "Research was not performed because the comparison details required for a reliable result are missing. Ask one focused clarifying question before trying again.";
        }

        var prompt = $"Research only {topic} evidence for the fixed customer market: {_options.Market}. " +
            $"Present monetary values in {_options.CurrencyCode}. " +
            $"Use this comparison context exactly as supplied: {comparisonContext}. " +
            $"Answer this public-information question: {researchQuestion}. " +
            $"Do not use, convert, extrapolate, or present evidence from outside {_options.Market} as a local benchmark. " +
            "If reliable local evidence is unavailable, say that no reliable local evidence was found. " +
            "Return concise facts and direct sources only; do not provide general knowledge or advice.";

        var response = await _agentFactory
            .Create()
            .RunAsync(prompt, cancellationToken: cancellationToken);
        return response.Text;
    }

    private static bool IsMissing(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var normalized = value.Trim();
        return MissingValueMarkers.Any(marker =>
            normalized.Equals(marker, StringComparison.OrdinalIgnoreCase));
    }
}
