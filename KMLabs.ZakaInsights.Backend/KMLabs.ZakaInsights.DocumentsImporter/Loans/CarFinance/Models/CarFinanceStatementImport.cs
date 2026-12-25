namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;

/// <summary>The essential agreement, capital position and activity reported on one vehicle finance statement.</summary>
public sealed record CarFinanceStatementImport(
    string AccountNumber, string InvoiceNumber, string VehicleDescription, string? RegistrationNumber,
    DateTime StatementDate, DateTime PeriodStart, DateTime PeriodEnd, DateTime CommencedOn, DateTime ExpiryDate,
    int OriginalTermMonths, int RemainingInstalments, decimal OriginalCapital, decimal OutstandingCapital,
    decimal ActualContractBalance, decimal InstalmentAmount, string Frequency, decimal BalloonResidual,
    decimal AdvanceAmount, decimal ArrearAmount, DateTime InstalmentDueDate, decimal InstalmentDueAmount,
    decimal AmountDue, decimal PaymentsReceived, decimal Interest, decimal Fees, decimal OpeningBalance,
    IReadOnlyList<CarFinanceTransactionImport> Transactions);
