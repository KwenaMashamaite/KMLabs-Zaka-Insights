using System.Diagnostics;
using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Records actual dispatched tool calls and authorization failures without recording any invocation data.</summary>
internal sealed class DiagnosticFinancialFunction(AIFunction tool, ILogger? logger) : AIFunction
{
    public override string Name => tool.Name;
    public override string Description => tool.Description;
    public override JsonElement JsonSchema => tool.JsonSchema;
    public override JsonElement? ReturnJsonSchema => tool.ReturnJsonSchema;
    public override IReadOnlyDictionary<string, object?> AdditionalProperties => tool.AdditionalProperties;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        using var span = FinancialChatDiagnostics.Start("financial_chat.tool");
        var timer = Stopwatch.StartNew();
        var outcome = "complete";
        try
        {
            return await tool.InvokeAsync(arguments, cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            outcome = "denied";
            throw;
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
            FinancialChatDiagnostics.Record(logger, span, Name, outcome, timer.ElapsedMilliseconds);
        }
    }
}
