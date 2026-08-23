namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities;

/// <summary>
/// Stores a user-managed API credential. The token secret is retained only as a hash.
/// </summary>
public sealed class PersonalAccessToken
{
    /// <summary>Gets or sets the token identifier.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the identifier of the account that owns the token.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the account that owns the token.</summary>
    public AuthUser User { get; set; } = null!;

    /// <summary>Gets or sets the customer-defined token name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the irreversible hash used to validate the token secret.</summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Gets or sets the masked token prefix displayed for recognition.</summary>
    public string TokenPrefix { get; set; } = string.Empty;

    /// <summary>Gets or sets whether the token can read budget periods.</summary>
    public bool CanReadBudgets { get; set; }

    /// <summary>Gets or sets whether the token can create, update, and finalize budget periods.</summary>
    public bool CanWriteBudgets { get; set; }

    /// <summary>Gets or sets whether the token can read budget proposals.</summary>
    public bool CanReadBudgetProposal { get; set; }

    /// <summary>Gets or sets whether the token can read budget items and rule options.</summary>
    public bool CanReadBudgetItems { get; set; }

    /// <summary>Gets or sets whether the token can create, update, and delete budget items.</summary>
    public bool CanWriteBudgetItems { get; set; }

    /// <summary>Gets or sets whether the token can read transactions matched to budget items.</summary>
    public bool CanReadBudgetItemTransactions { get; set; }

    /// <summary>Gets or sets when the current token secret was created in UTC.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Gets or sets when the token was last authenticated in UTC.</summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>Gets or sets when the token expires in UTC, or <see langword="null"/> when it does not expire.</summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>Gets or sets when the token was revoked in UTC.</summary>
    public DateTime? RevokedAt { get; set; }
}
