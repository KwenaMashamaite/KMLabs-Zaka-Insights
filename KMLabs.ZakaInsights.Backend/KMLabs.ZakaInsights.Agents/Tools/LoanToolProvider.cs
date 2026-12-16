using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes loan and credit-card positions derived from imported financial data.</summary>
public sealed class LoanToolProvider : IAgentToolProvider
{
    private readonly ILoanService _service;
    private readonly ILogger<LoanToolProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="LoanToolProvider"/> class.</summary>
    /// <param name="service">The loan service for the signed-in user.</param>
    /// <param name="logger">The logger used to record tool activity.</param>
    public LoanToolProvider(ILoanService service, ILogger<LoanToolProvider> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <inheritdoc />
    public string ProviderName => "Loans and credit cards";

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool("loans/balances/overview", AgentToolKind.Read, AIFunctionFactory.Create(GetLoanOverviewAsync), "loans/balances/cards", "accounts/credit/utilization"),
            new AgentTool("loans/balances/cards", AgentToolKind.Read, AIFunctionFactory.Create(GetCreditCardOverviewAsync), "accounts/credit/utilization")
        ];
    }

    [Description("Gets the user's complete debt overview across all supported loan and credit categories.")]
    private async Task<string> GetLoanOverviewAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Tool invoked: Loans.GetOverview");
        return JsonSerializer.Serialize(await _service.GetOverviewAsync(cancellationToken));
    }

    [Description("Gets the user's latest credit-card positions from imported statements, including each card's provider, account, credit limit, amount owed, available credit, utilization percentage, statement end date, and combined totals. Always use this for credit limits, credit-card balances, available credit, or utilization.")]
    private async Task<string> GetCreditCardOverviewAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Tool invoked: CreditCards.GetOverview");
        var overview = await _service.GetCreditCardOverviewAsync(cancellationToken);
        return overview.CreditCards.Count == 0
            ? "No imported credit card data found."
            : JsonSerializer.Serialize(overview);
    }
}
