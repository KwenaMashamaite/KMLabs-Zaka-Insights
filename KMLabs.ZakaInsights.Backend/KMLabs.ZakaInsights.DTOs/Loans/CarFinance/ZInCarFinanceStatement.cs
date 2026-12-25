namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>The financial position and agreement terms reported by a source statement.</summary>
public sealed record ZInCarFinanceStatement(
    int Id, int AccountId, int? DocumentId, string VehicleDescription, string? RegistrationNumber,
    DateTime StatementDate, DateTime PeriodStart, DateTime PeriodEnd, DateTime CommencedOn, DateTime ExpiryDate,
    int OriginalTermMonths, int RemainingInstalments, decimal OriginalCapital, decimal OutstandingCapital,
    decimal ActualContractBalance, decimal InstalmentAmount, string Frequency, decimal BalloonResidual,
    decimal AdvanceAmount, decimal ArrearAmount, DateTime InstalmentDueDate, decimal InstalmentDueAmount,
    decimal AmountDue, decimal PaymentsReceived, decimal Interest, decimal Fees, decimal OpeningBalance);
