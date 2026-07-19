using System.Text.Json;
using System.Text.Json.Serialization;
using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <inheritdoc />
    public sealed class BudgetAnalysisAgentService : IBudgetAnalysisAgent
    {
        private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();
        private readonly BudgetAnalysisAgentFactory _factory;

        public BudgetAnalysisAgentService(BudgetAnalysisAgentFactory factory)
        {
            _factory = factory;
        }

        /// <inheritdoc />
        public async Task<BudgetAnalysisInsight> AnalyzeAsync(
            BudgetAnalysisInput input,
            CancellationToken ct = default)
        {
            var prompt = "Prepare the reasoning-based sections of an Advanced budget report. Use your judgement to determine what the supplied evidence means for each section.\n" +
                "Section requirements:\n" +
                "- executiveSummary: orient the customer to the period's financial outcome and the context needed to understand it.\n" +
                "- keyInsights: reveal the most useful implications or patterns that a customer may not recognise by reading the calculated tables alone.\n" +
                "- spendingHighlights: provide concise supporting observations that deserve attention.\n" +
                "- performanceInterpretation: help the customer understand the overall budget-performance picture shown by the chart and findings table.\n" +
                "- comparisonSummary: explain the significance of the current period relative to the supplied previous period.\n" +
                "- dailyPatternInterpretation: help the customer understand the shape of spending across the period.\n" +
                "- recommendations: provide evidence-based actions relevant to this specific period.\n" +
                "- nextPeriodFocus: identify the most valuable focus for the next budget period.\n" +
                "Respect each category's targetType and status. Spending above a Minimum target is positive and must not be described as overspending; spending below it means the target was not met.\n" +
                "Return only one JSON object with this exact shape. Every array item must be an object with title, content and tone string properties. Tone must be Positive, Warning, Focus or Neutral.\n" +
                "{\"executiveSummary\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"keyInsights\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"spendingHighlights\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"performanceInterpretation\":\"\",\"comparisonSummary\":\"\",\"dailyPatternInterpretation\":\"\",\"recommendations\":[{\"title\":\"\",\"content\":\"\",\"tone\":\"Neutral\"}],\"nextPeriodFocus\":\"\"}\n" +
                "Use no more than 5 executiveSummary items, 6 keyInsights, 5 spendingHighlights and 4 recommendations so the content fits the report. " +
                "All values are already calculated and display-formatted; reproduce them exactly and perform no arithmetic. Calculated evidence:\n" +
                JsonSerializer.Serialize(input, JsonOptions);
            var response = await _factory.Create().RunAsync(prompt, cancellationToken: ct);
            var json = ExtractJson(response.Text);

            var result = JsonSerializer.Deserialize<BudgetAnalysisInsight>(json, JsonOptions)
                ?? throw new InvalidOperationException("The budget analysis agent returned no structured insight content.");
            return Normalize(result);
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
            Normalize(value.ExecutiveSummary, 5, 420),
            Normalize(value.KeyInsights, 6, 360),
            Normalize(value.SpendingHighlights, 5, 220),
            Limit(value.PerformanceInterpretation, 500),
            Limit(value.ComparisonSummary, 500),
            Limit(value.DailyPatternInterpretation, 500),
            Normalize(value.Recommendations, 4, 520),
            Limit(value.NextPeriodFocus, 420));

        private static IReadOnlyList<BudgetAnalysisNarrative> Normalize(
            IReadOnlyList<BudgetAnalysisNarrative>? values,
            int count,
            int contentLength) => (values ?? [])
                .Take(count)
                .Select(item => new BudgetAnalysisNarrative(
                    Limit(item.Title, 100),
                    Limit(item.Content, contentLength),
                    Limit(item.Tone, 20)))
                .ToList();

        private static string Limit(string? value, int length)
        {
            var clean = string.Join(' ', (value ?? string.Empty).Split(
                ['\r', '\n', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return clean.Length <= length ? clean : $"{clean[..(length - 3)]}...";
        }

        private static JsonSerializerOptions CreateJsonOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new BudgetAnalysisNarrativeConverter());
            return options;
        }

        /// <summary>
        /// Converts narrowly supported narrative shapes into the report's strongly typed contract.
        /// </summary>
        private sealed class BudgetAnalysisNarrativeConverter : JsonConverter<BudgetAnalysisNarrative>
        {
            public override BudgetAnalysisNarrative Read(
                ref Utf8JsonReader reader,
                Type typeToConvert,
                JsonSerializerOptions options)
            {
                if (reader.TokenType == JsonTokenType.String)
                    return new BudgetAnalysisNarrative("Insight", reader.GetString() ?? string.Empty);

                if (reader.TokenType != JsonTokenType.StartObject)
                    throw new JsonException("A budget analysis narrative must be a string or an object.");

                using var document = JsonDocument.ParseValue(ref reader);
                var root = document.RootElement;
                var title = ReadString(root, "title", "heading", "label") ?? "Insight";
                var content = ReadString(root, "content", "summary", "description", "text", "insight") ?? string.Empty;
                var tone = ReadString(root, "tone", "status") ?? "Neutral";
                return new BudgetAnalysisNarrative(title, content, tone);
            }

            public override void Write(
                Utf8JsonWriter writer,
                BudgetAnalysisNarrative value,
                JsonSerializerOptions options)
            {
                writer.WriteStartObject();
                writer.WriteString("title", value.Title);
                writer.WriteString("content", value.Content);
                writer.WriteString("tone", value.Tone);
                writer.WriteEndObject();
            }

            private static string? ReadString(JsonElement element, params string[] names)
            {
                foreach (var property in element.EnumerateObject())
                {
                    if (names.Any(name => string.Equals(name, property.Name, StringComparison.OrdinalIgnoreCase)) &&
                        property.Value.ValueKind == JsonValueKind.String)
                        return property.Value.GetString();
                }

                return null;
            }
        }
    }
}
