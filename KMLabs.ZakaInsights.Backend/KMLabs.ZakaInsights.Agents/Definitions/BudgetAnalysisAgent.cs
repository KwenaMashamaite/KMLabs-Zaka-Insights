using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Skills;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Definitions;

/// <summary>Analyzes one prepared budget report without chat history or access to unrelated data.</summary>
public sealed class BudgetAnalysisAgent : HeadlessAgent
{
    /// <summary>Creates the budget-analysis definition with the common headless runner.</summary>
    /// <param name="runner">The runner used to execute budget report sections.</param>
    public BudgetAnalysisAgent(IHeadlessAgentRunner runner) : base(runner)
    {
    }

    /// <inheritdoc />
    protected override string Name => "BudgetAnalysisAgent";

    /// <inheritdoc />
    protected override string Description => "Produces structured analysis from a prepared budget report model.";

    private static readonly string SystemInstructions = AgentInstructions.Load("budget-analysis-instructions.md");

    /// <inheritdoc />
    protected override string Instructions => SystemInstructions;

    /// <summary>Runs a report task with only the supplied, pre-calculated report's read-only tools.</summary>
    /// <param name="input">The prepared report data for this request.</param>
    /// <param name="task">The prompt for a report section.</param>
    /// <param name="ct">Cancels the report analysis.</param>
    /// <returns>The raw response text for the requested section.</returns>
    public Task<string> AnalyzeAsync(BudgetAnalysisInput input, string task, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return RunAsync(task, new BudgetReportDataSkill(input).GetTools().Cast<AITool>().ToArray(), ct);
    }
}
