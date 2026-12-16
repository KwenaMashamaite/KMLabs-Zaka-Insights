using System.Net.Http.Headers;
using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Reads only explicitly scoped OpenAI project cost and usage from the official Admin API.</summary>
public sealed class OpenAiUsageProvider(HttpClient http, IOptions<OpenAiUsageOptions> configured, ILogger<OpenAiUsageProvider> logger)
    : IAiUsageProvider
{
    private readonly OpenAiUsageOptions _options = configured.Value;

    /// <inheritdoc />
    public string Key => "OpenAI";

    /// <inheritdoc />
    public async Task<AiUsageProviderReport> GetAsync(DateOnly from, DateOnly untilExclusive, bool includeUsage, CancellationToken ct)
    {
        var project = _options.ProjectId;
        if (project is not { Length: > 5 and <= 120 } || !project.StartsWith("proj_", StringComparison.Ordinal) ||
            !project.AsSpan(5).ToArray().All(char.IsAsciiLetterOrDigit) ||
            string.IsNullOrWhiteSpace(_options.AdminApiKey) ||
            untilExclusive.DayNumber - from.DayNumber is < 1 or > 31)
        {
            return new(Key, "OpenAI project only", null, "not_configured", null, null, []);
        }

        var costs = ReadAsync("costs", project, from, untilExclusive, groupByModel: false, ct);
        var usage = includeUsage
            ? ReadAsync("usage/completions", project, from, untilExclusive, groupByModel: true, ct)
            : Task.FromResult<IReadOnlyList<JsonElement>?>(null);
        await Task.WhenAll(costs, usage);
        var (reportedCost, currency) = SummarizeCost(await costs);
        var rows = await usage;
        var models = (rows ?? []).Where(item => Text(item, "model") is { Length: > 0 and <= 120 })
            .GroupBy(item => Text(item, "model")!, StringComparer.Ordinal)
            .Select(group => new AiUsageProviderModel(group.Key, group.Sum(item => Number(item, "num_model_requests")),
                group.Sum(item => Number(item, "input_tokens")), group.Sum(item => Number(item, "output_tokens"))))
            .OrderByDescending(model => model.Requests).ToArray();
        var status = reportedCost.HasValue && (!includeUsage || models.Length > 0) ? "available" :
            reportedCost.HasValue || models.Length > 0 ? "partial" : "unavailable";
        return new(Key, "OpenAI project only", project, status, reportedCost, currency, models);
    }

    private async Task<IReadOnlyList<JsonElement>?> ReadAsync(string path, string project, DateOnly from,
        DateOnly untilExclusive, bool groupByModel, CancellationToken ct)
    {
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var end = new DateTimeOffset(untilExclusive.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var query = $"https://api.openai.com/v1/organization/{path}?start_time={start}&end_time={end}&bucket_width=1d&limit=31" +
            $"&project_ids%5B%5D={Uri.EscapeDataString(project)}&group_by%5B%5D=project_id" +
            (groupByModel ? "&group_by%5B%5D=model" : "");
        var data = new List<JsonElement>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? cursor = null;
        try
        {
            for (var page = 0; page < 8; page++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, query +
                    (cursor is null ? "" : "&page=" + Uri.EscapeDataString(cursor)));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.AdminApiKey);
                using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var parsed = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var root = parsed.RootElement;
                if (!root.TryGetProperty("data", out var buckets) || buckets.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                foreach (var bucket in buckets.EnumerateArray())
                {
                    if (!bucket.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                    {
                        return null;
                    }

                    foreach (var item in results.EnumerateArray())
                    {
                        if (string.Equals(Text(item, "project_id"), project, StringComparison.Ordinal))
                        {
                            data.Add(item.Clone());
                        }
                    }
                }

                if (!root.TryGetProperty("has_more", out var more) || more.ValueKind == JsonValueKind.False)
                {
                    return data;
                }

                cursor = Text(root, "next_page");
                if (more.ValueKind != JsonValueKind.True || cursor is not { Length: > 0 and <= 1000 } || !seen.Add(cursor))
                {
                    return null;
                }
            }
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("OpenAI project usage was unavailable. ErrorType={ErrorType}", exception.GetType().Name);
        }

        return null; // Never show incomplete pagination as a complete cost.
    }

    private static (decimal? Cost, string? Currency) SummarizeCost(IReadOnlyList<JsonElement>? rows)
    {
        if (rows is not { Count: > 0 }) return (null, null);
        decimal cost = 0;
        string? currency = null;
        foreach (var item in rows)
        {
            if (!item.TryGetProperty("amount", out var amount) ||
                !amount.TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var number) ||
                Text(amount, "currency") is not { Length: 3 } found || !found.All(char.IsAsciiLetter) ||
                currency is not null && !currency.Equals(found, StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            currency = found;
            cost += number;
        }

        return (cost, currency?.ToUpperInvariant());
    }

    private static string? Text(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;

    private static long Number(JsonElement element, string key) =>
        element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) ? number : 0;
}
