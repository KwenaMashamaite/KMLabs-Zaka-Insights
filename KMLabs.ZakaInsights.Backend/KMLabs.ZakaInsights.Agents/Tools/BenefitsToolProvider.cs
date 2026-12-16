using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes employer-provided benefit data derived from imported statements.</summary>
public sealed class BenefitsToolProvider : IAgentToolProvider
{
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web);

    private readonly IBenefitsService _service;
    private readonly StandardBankPetrolCardDbContext _database;

    /// <summary>Initializes a new instance of the <see cref="BenefitsToolProvider"/> class.</summary>
    /// <param name="service">The benefits service for the signed-in user.</param>
    /// <param name="database">The scoped store for the supported petrol-card provider.</param>
    public BenefitsToolProvider(IBenefitsService service, StandardBankPetrolCardDbContext database)
    {
        _service = service;
        _database = database;
    }

    /// <inheritdoc />
    public string CapabilityKey => BenefitsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(BenefitsCapability.PetrolCard, BenefitsCapability.Operations.PetrolCardRead, AgentPermissionKind.Read,
                AIFunctionFactory.Create(GetPetrolCardsAsync)),
            new AgentTool(BenefitsCapability.PetrolCard, BenefitsCapability.Operations.UpdateTrackedPetrolCardLimit,
                AgentPermissionKind.Write, AIFunctionFactory.Create(UpdateTrackedLimitSchema, "UpdateTrackedPetrolCardLimit"),
                new AgentToolPermissionRequirement(BenefitsCapability.PetrolCard, BenefitsCapability.Operations.PetrolCardRead, AgentPermissionKind.Read))
            {
                WriteContract = new AgentWriteContract(AgentMutationKind.Update, PrepareLimitAsync, CommitLimitAsync)
            }
        ];
    }

    [Description("Gets all employer petrol-card benefits, company limits, imported statement periods, transactions, litres, and costs for the user.")]
    private async Task<string> GetPetrolCardsAsync(CancellationToken cancellationToken = default)
    {
        var cards = await _service.GetPetrolCardsAsync(cancellationToken);
        return cards.Count == 0 ? "No imported petrol card data found." : JsonSerializer.Serialize(cards);
    }

    private async Task<AgentWritePlan?> PrepareLimitAsync(AIFunctionArguments arguments, CancellationToken ct)
    {
        return Read(arguments) is { } request ? (await PrepareAsync(request, ct))?.Plan : null;
    }

    private async Task<bool> CommitLimitAsync(AIFunctionArguments arguments, string stateToken, CancellationToken ct)
    {
        if (Read(arguments) is not { } request || !IsSupported(request.Provider))
        {
            return false;
        }

        await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await PrepareAsync(request, ct) is not { } approved || approved.Plan.StateToken != stateToken)
        {
            return false;
        }

        await _service.UpdatePetrolCardLimitAsync(approved.Provider, request.PetrolCardId, request.CompanyLimit, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private async Task<(AgentWritePlan Plan, string Provider)?> PrepareAsync(ChatTrackedPetrolCardLimitRequest request, CancellationToken ct)
    {
        if (request.PetrolCardId <= 0 || !IsSupported(request.Provider) || request.CompanyLimit < 0m ||
            decimal.Round(request.CompanyLimit, 2) != request.CompanyLimit)
        {
            return null;
        }

        var cards = await _service.GetPetrolCardsAsync(ct);
        var card = cards.SingleOrDefault(item => item.Id == request.PetrolCardId && IsSupported(item.Provider));
        if (card is null || card.CompanyLimit == request.CompanyLimit)
        {
            return null;
        }

        var snapshot = new { card.Id, card.Provider, OldLimit = card.CompanyLimit, NewLimit = request.CompanyLimit };
        var token = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(snapshot, InputOptions)));
        return (new AgentWritePlan($"{card.Provider} petrol card (#{card.Id})",
            [$"Tracked monthly company contribution: {Rand(card.CompanyLimit)} → {Rand(request.CompanyLimit)}.",
             "Future views use this figure to calculate employee contribution. Existing statement and transaction data are not changed.",
             "This changes tracking in ZakaInsights only, not the actual bank card limit."], token), card.Provider);
    }

    private static ChatTrackedPetrolCardLimitRequest? Read(AIFunctionArguments arguments)
    {
        if (!arguments.TryGetValue("request", out var input) || input is null)
        {
            return null;
        }

        try
        {
            var json = input is JsonElement element ? element : JsonSerializer.SerializeToElement(input, InputOptions);
            return json.Deserialize<ChatTrackedPetrolCardLimitRequest>(InputOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsSupported(string? provider) =>
        string.Equals(provider?.Trim().Replace(" ", "", StringComparison.Ordinal), "StandardBank", StringComparison.OrdinalIgnoreCase);

    private static string Rand(decimal value) => "R" + value.ToString("N2", CultureInfo.InvariantCulture);

    [Description("Propose changing the monthly company contribution tracked for one exact owned petrol card, identified by provider and internal card ID. Zero is allowed. This does not change the real card limit.")]
    private static string UpdateTrackedLimitSchema(ChatTrackedPetrolCardLimitRequest request) =>
        throw new InvalidOperationException("Petrol-card tracking changes must use the Financial Chat approval flow.");
}
