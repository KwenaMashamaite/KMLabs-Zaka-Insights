using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Definitions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <inheritdoc />
    public sealed class BudgetAnalysisAgentService : IBudgetAnalysisAgent
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly BudgetAnalysisAgent _agent;

        /// <summary>Creates the report analysis service with its dedicated headless agent.</summary>
        /// <param name="agent">The budget report analysis definition.</param>
        public BudgetAnalysisAgentService(BudgetAnalysisAgent agent)
        {
            _agent = agent;
        }

        /// <inheritdoc />
        public async Task<BudgetAnalysisInsight> AnalyzeAsync(
            BudgetAnalysisInput input,
            CancellationToken ct = default)
        {
            var executiveTask = GenerateSectionAsync<ExecutiveSection>(
                input,
                "Executive summary",
                "Return 2-3 prioritised points explaining how well the budget held up, where it may be vulnerable and which decision matters most. Keep each point to no more than two short sentences. Do not repeat the headline totals.",
                "{\"items\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}]}",
                ct);
            var insightsTask = GenerateSectionAsync<KeyInsightsSection>(
                input,
                "Key insights and spending highlights",
                "Return 3-5 key insights that connect relevant facts and explain why they matter, plus 2-4 concise highlights only where a pattern warrants a decision, investigation or protection. Keep each item to one or two short sentences and one clear idea. Do not describe charts or list visible results.",
                "{\"keyInsights\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"spendingHighlights\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}]}",
                ct);
            var performanceTask = GenerateSectionAsync<PerformanceSection>(
                input,
                "Budget performance interpretation",
                "In no more than two short sentences, explain what the mix of category outcomes means for whether the budget is realistic and where control is strong or fragile. Do not list category results.",
                "{\"content\":\"\"}",
                ct);
            var comparisonTask = GenerateSectionAsync<ComparisonSection>(
                input,
                "Period comparison",
                "In no more than two short sentences, explain whether the available history gives you more or less room in your budget, whether it is a one-period change or a pattern, and the single most useful response. Return an empty content string when no comparison history is available.",
                "{\"content\":\"\"}",
                ct);
            var dailyPatternTask = GenerateSectionAsync<DailyPatternSection>(
                input,
                "Daily spending pattern",
                "In no more than two short sentences, explain the practical meaning of spending timing and suggest one relevant control. Do not list high-spend dates. Return an empty content string when there is no meaningful timing evidence.",
                "{\"content\":\"\"}",
                ct);
            var recommendationsTask = GenerateSectionAsync<RecommendationsSection>(
                input,
                "Recommendations and next-period focus",
                "Return 3-4 prioritised actions. Keep each action to no more than two short sentences covering what to do, why it matters and what to watch next period. Also return one highest-value focus in no more than two short sentences with a clear checkpoint. Avoid generic advice.",
                "{\"recommendations\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"nextPeriodFocus\":\"\"}",
                ct);

            await Task.WhenAll(
                executiveTask,
                insightsTask,
                performanceTask,
                comparisonTask,
                dailyPatternTask,
                recommendationsTask);

            var executive = await executiveTask;
            var insights = await insightsTask;
            var performance = await performanceTask;
            var comparison = await comparisonTask;
            var dailyPattern = await dailyPatternTask;
            var recommendations = await recommendationsTask;
            var result = new BudgetAnalysisInsight(
                executive.Items,
                insights.KeyInsights,
                insights.SpendingHighlights,
                performance.Content,
                comparison.Content,
                dailyPattern.Content,
                recommendations.Recommendations,
                recommendations.NextPeriodFocus);

            return Normalize(result);
        }

        private async Task<T> GenerateSectionAsync<T>(
            BudgetAnalysisInput input,
            string sectionName,
            string sectionInstructions,
            string responseShape,
            CancellationToken ct)
        {
            var prompt = $"Prepare only the {sectionName} section of the {input.PeriodLabel} budget report. " +
                "Call the report data skills that provide the context needed for this section. Decide for yourself which facts matter and how they connect. " +
                "Speak directly to the person reading their own report using 'you' and 'your'. Use plain, natural language and no internal field names or analyst jargon. " +
                "Do not restate visible amounts, statuses, dates or trends without explaining why they matter and what the reader can do. " +
                "Every content value must end with a complete sentence. Never use an ellipsis or leave a sentence unfinished. Remove secondary detail instead of trailing off. " +
                sectionInstructions + " Values returned by the skills are already calculated; reproduce any value exactly and perform no arithmetic. " +
                "Return JSON only, using this exact shape: " + responseShape;
            using var span = FinancialChatDiagnostics.Start("assistant.analysis");
            var response = await _agent.AnalyzeAsync(input, prompt, ct);
            var json = ExtractJson(response);

            return JsonSerializer.Deserialize<T>(json, JsonOptions)
                ?? throw new InvalidOperationException($"The budget analysis agent returned no structured content for {sectionName}.");
        }

        private static string ExtractJson(string value)
        {
            var start = value.IndexOf('{');
            var end = value.LastIndexOf('}');
            if (start < 0 || end < start)
                throw new InvalidOperationException("The budget analysis agent returned invalid structured content.");
            return value[start..(end + 1)];
        }

        private static BudgetAnalysisInsight Normalize(BudgetAnalysisInsight value) => new(
            Normalize(value.ExecutiveSummary, 3, 320),
            Normalize(value.KeyInsights, 5, 300),
            Normalize(value.SpendingHighlights, 4, 180),
            LimitCompleteSentence(value.PerformanceInterpretation, 360),
            LimitCompleteSentence(value.ComparisonSummary, 360),
            LimitCompleteSentence(value.DailyPatternInterpretation, 360),
            Normalize(value.Recommendations, 4, 360),
            LimitCompleteSentence(value.NextPeriodFocus, 300));

        private static IReadOnlyList<BudgetAnalysisNarrative> Normalize(
            IReadOnlyList<BudgetAnalysisNarrative>? values,
            int count,
            int contentLength) => (values ?? [])
                .Where(item => !string.IsNullOrWhiteSpace(item.Title) && !string.IsNullOrWhiteSpace(item.Content))
                .Take(count)
                .Select(item => new BudgetAnalysisNarrative(
                    Limit(item.Title, 100),
                    LimitCompleteSentence(item.Content, contentLength),
                    Limit(item.Tone, 20)))
                .ToList();

        private static string LimitCompleteSentence(string? value, int length)
        {
            var clean = Clean(value);
            if (clean.Length <= length)
            {
                return clean;
            }

            var candidate = clean[..length];
            var sentenceEnd = candidate.LastIndexOfAny(['.', '!', '?']);
            if (sentenceEnd >= length / 2)
            {
                return candidate[..(sentenceEnd + 1)].Trim();
            }

            var nextSentenceEnd = clean.IndexOfAny(['.', '!', '?'], length);
            return nextSentenceEnd >= 0
                ? clean[..(nextSentenceEnd + 1)].Trim()
                : clean;
        }

        private static string Limit(string? value, int length)
        {
            var clean = Clean(value);
            return clean.Length <= length ? clean : $"{clean[..(length - 3)]}...";
        }

        private static string Clean(string? value)
        {
            return string.Join(' ', (value ?? string.Empty).Split(
                ['\r', '\n', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        private sealed record ExecutiveSection(IReadOnlyList<BudgetAnalysisNarrative> Items);

        private sealed record KeyInsightsSection(
            IReadOnlyList<BudgetAnalysisNarrative> KeyInsights,
            IReadOnlyList<BudgetAnalysisNarrative> SpendingHighlights);

        private sealed record PerformanceSection(string Content);

        private sealed record ComparisonSection(string Content);

        private sealed record DailyPatternSection(string Content);

        private sealed record RecommendationsSection(
            IReadOnlyList<BudgetAnalysisNarrative> Recommendations,
            string NextPeriodFocus);
    }
}
