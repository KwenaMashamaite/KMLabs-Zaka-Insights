using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>A provider-reported vehicle finance statement and agreement snapshot.</summary>
public sealed class CarFinanceStatement
{
    /// <summary>The internal identifier.</summary>
    public int Id { get; set; }

    /// <summary>The internal identifier of the finance agreement.</summary>
    public int AccountId { get; set; }

    /// <summary>The finance agreement to which this statement belongs.</summary>
    public CarFinanceAccount Account { get; set; } = null!;

    /// <summary>The identifier of the retained protected PDF, if one is available.</summary>
    public int? DocumentId { get; set; }

    /// <summary>The provider's statement invoice reference.</summary>
    public string InvoiceNumber { get; set; } = string.Empty;

    /// <summary>The provider-reported description of the financed vehicle.</summary>
    [Encrypted]
    public string VehicleDescription { get; set; } = string.Empty;

    /// <summary>The reported vehicle registration number, if available.</summary>
    [Encrypted]
    public string? RegistrationNumber { get; set; }

    /// <summary>The date on which the provider issued the statement.</summary>
    public DateTime StatementDate { get; set; }

    /// <summary>The inclusive start date of the statement period.</summary>
    public DateTime PeriodStart { get; set; }

    /// <summary>The inclusive end date of the statement period.</summary>
    public DateTime PeriodEnd { get; set; }

    /// <summary>The agreement commencement date.</summary>
    public DateTime CommencedOn { get; set; }

    /// <summary>The agreement expiry date.</summary>
    public DateTime ExpiryDate { get; set; }

    /// <summary>The original agreement term in months.</summary>
    public int OriginalTermMonths { get; set; }

    /// <summary>The number of instalments remaining as reported on the statement.</summary>
    public int RemainingInstalments { get; set; }

    /// <summary>The original capital balance of the agreement.</summary>
    [Encrypted]
    public decimal OriginalCapital { get; set; }

    /// <summary>The outstanding capital balance reported at the end of the statement period.</summary>
    [Encrypted]
    public decimal OutstandingCapital { get; set; }

    /// <summary>The provider-reported actual contract balance, distinct from the outstanding capital balance.</summary>
    [Encrypted]
    public decimal ActualContractBalance { get; set; }

    /// <summary>The regular instalment amount reported by the provider.</summary>
    [Encrypted]
    public decimal InstalmentAmount { get; set; }

    /// <summary>The provider-reported frequency of instalments.</summary>
    public string Frequency { get; set; } = string.Empty;

    /// <summary>The balloon or residual amount specified by the agreement.</summary>
    [Encrypted]
    public decimal BalloonResidual { get; set; }

    /// <summary>The advance amount reported by the provider.</summary>
    [Encrypted]
    public decimal AdvanceAmount { get; set; }

    /// <summary>The arrears amount reported by the provider.</summary>
    [Encrypted]
    public decimal ArrearAmount { get; set; }

    /// <summary>The reported due date for the instalment.</summary>
    public DateTime InstalmentDueDate { get; set; }

    /// <summary>The amount of the instalment due on the reported due date.</summary>
    [Encrypted]
    public decimal InstalmentDueAmount { get; set; }

    /// <summary>The total amount due as reported by the provider.</summary>
    [Encrypted]
    public decimal AmountDue { get; set; }

    /// <summary>The total payments received during the statement period.</summary>
    [Encrypted]
    public decimal PaymentsReceived { get; set; }

    /// <summary>The interest reported for the statement period.</summary>
    [Encrypted]
    public decimal Interest { get; set; }

    /// <summary>The fees levied during the statement period.</summary>
    [Encrypted]
    public decimal Fees { get; set; }

    /// <summary>The capital balance brought forward at the start of the statement period.</summary>
    [Encrypted]
    public decimal OpeningBalance { get; set; }

    /// <summary>The UTC time at which the statement data was imported.</summary>
    public DateTime UploadedAtUtc { get; set; }

    /// <summary>The provider-reported transactions for the statement period.</summary>
    public ICollection<CarFinanceTransaction> Transactions { get; set; } = [];
}
