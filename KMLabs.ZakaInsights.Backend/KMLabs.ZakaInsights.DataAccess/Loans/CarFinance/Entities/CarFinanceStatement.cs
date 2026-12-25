using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

/// <summary>A provider-reported vehicle finance statement and agreement snapshot.</summary>
public sealed class CarFinanceStatement
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public CarFinanceAccount Account { get; set; } = null!;
    public int? DocumentId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    [Encrypted]
    public string VehicleDescription { get; set; } = string.Empty;
    [Encrypted]
    public string? RegistrationNumber { get; set; }
    public DateTime StatementDate { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime CommencedOn { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int OriginalTermMonths { get; set; }
    public int RemainingInstalments { get; set; }
    [Encrypted]
    public decimal OriginalCapital { get; set; }
    [Encrypted]
    public decimal OutstandingCapital { get; set; }
    [Encrypted]
    public decimal ActualContractBalance { get; set; }
    [Encrypted]
    public decimal InstalmentAmount { get; set; }
    public string Frequency { get; set; } = string.Empty;
    [Encrypted]
    public decimal BalloonResidual { get; set; }
    [Encrypted]
    public decimal AdvanceAmount { get; set; }
    [Encrypted]
    public decimal ArrearAmount { get; set; }
    public DateTime InstalmentDueDate { get; set; }
    [Encrypted]
    public decimal InstalmentDueAmount { get; set; }
    [Encrypted]
    public decimal AmountDue { get; set; }
    [Encrypted]
    public decimal PaymentsReceived { get; set; }
    [Encrypted]
    public decimal Interest { get; set; }
    [Encrypted]
    public decimal Fees { get; set; }
    [Encrypted]
    public decimal OpeningBalance { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public ICollection<CarFinanceTransaction> Transactions { get; set; } = [];
}
