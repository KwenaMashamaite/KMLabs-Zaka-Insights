using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Records token metadata without passing prompts, outputs, or account identifiers to monitoring.</summary>
internal sealed class UsageReportingChatClient(IChatClient inner, AiWorkloadUsageRecorder recorder,
    string provider, string model, string workload, ILogger? logger) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        using var span = FinancialChatDiagnostics.Start("financial_chat.provider");
        var timer = Stopwatch.StartNew();
        var outcome = "complete";
        try
        {
            var response = await InnerClient.GetResponseAsync(messages, options, cancellationToken);
            await recorder.RecordAsync(provider, model, workload, response.Usage, cancellationToken);
            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            outcome = "cancelled";
            throw;
        }
        catch
        {
            outcome = "failed";
            throw;
        }
        finally
        {
            FinancialChatDiagnostics.Record(logger, span, "chat.provider", outcome, timer.ElapsedMilliseconds, provider, model);
        }
    }
}
