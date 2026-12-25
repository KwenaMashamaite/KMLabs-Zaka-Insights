namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>One owner-specific vehicle finance agreement.</summary>
public sealed class CarFinanceAccount
{
    /// <summary>The internal identifier.</summary>
    public int Id { get; set; }

    /// <summary>The identifier of the user who owns the finance agreement.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>The stable identifier of the finance provider.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>The provider's finance agreement account reference.</summary>
    public string AccountNumber { get; set; } = string.Empty;

    /// <summary>The UTC time at which the finance agreement was first imported.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>The imported statements belonging to the finance agreement.</summary>
    public ICollection<CarFinanceStatement> Statements { get; set; } = [];
}
