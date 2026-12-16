using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes salary information derived from imported payslips.</summary>
public sealed class SalaryToolProvider : IAgentToolProvider
{
    private readonly ISalaryService _service;

    /// <summary>Initializes a new instance of the <see cref="SalaryToolProvider"/> class.</summary>
    /// <param name="service">The salary service for the signed-in user.</param>
    public SalaryToolProvider(ISalaryService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => SalaryCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(SalaryCapability.Payslips, SalaryCapability.Operations.PayslipsList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetPaySlipsAsync)),
            new AgentTool(SalaryCapability.Payslips, SalaryCapability.Operations.PayslipsView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetPaySlipAsync))
        ];
    }

    [Description("Gets the user's imported payslips, optionally filtered by employer, description, or other searchable payslip text.")]
    private async Task<string> GetPaySlipsAsync(
        [Description("Optional payslip search text. Omit it to return all imported payslips.")] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var payslips = await _service.GetPaySlipsAsync(search, cancellationToken);
        return payslips.Count == 0 ? "No imported payslips found." : JsonSerializer.Serialize(payslips);
    }

    [Description("Gets the user's imported payslip for one salary month.")]
    private async Task<string> GetPaySlipAsync(
        [Description("A date within the requested salary month.")] DateTime salaryMonth,
        CancellationToken cancellationToken = default)
    {
        var payslip = await _service.GetPaySlipAsync(salaryMonth, cancellationToken);
        return payslip is null ? "No imported payslip found for the requested month." : JsonSerializer.Serialize(payslip);
    }
}
