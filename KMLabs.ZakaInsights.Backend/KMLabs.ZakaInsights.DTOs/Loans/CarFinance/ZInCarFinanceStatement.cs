namespace KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

/// <summary>The financial position and agreement terms reported by a source statement.</summary>
/// <param name="Id">The internal identifier.</param>
/// <param name="AccountId">The internal identifier of the finance agreement.</param>
/// <param name="DocumentId">The identifier of the retained protected PDF, if one is available.</param>
/// <param name="VehicleDescription">The provider-reported description of the financed vehicle.</param>
/// <param name="RegistrationNumber">The reported vehicle registration number, if available.</param>
/// <param name="StatementDate">The date on which the provider issued the statement.</param>
/// <param name="PeriodStart">The inclusive start date of the statement period.</param>
/// <param name="PeriodEnd">The inclusive end date of the statement period.</param>
/// <param name="CommencedOn">The agreement commencement date.</param>
/// <param name="ExpiryDate">The agreement expiry date.</param>
/// <param name="OriginalTermMonths">The original agreement term in months.</param>
/// <param name="RemainingInstalments">The number of instalments remaining as reported on the statement.</param>
/// <param name="OriginalCapital">The original capital balance of the agreement.</param>
/// <param name="OutstandingCapital">The outstanding capital balance reported at the end of the statement period.</param>
/// <param name="ActualContractBalance">The provider-reported actual contract balance, distinct from the outstanding capital balance.</param>
/// <param name="InstalmentAmount">The regular instalment amount reported by the provider.</param>
/// <param name="Frequency">The provider-reported frequency of instalments.</param>
/// <param name="BalloonResidual">The balloon or residual amount specified by the agreement.</param>
/// <param name="AdvanceAmount">The advance amount reported by the provider.</param>
/// <param name="ArrearAmount">The arrears amount reported by the provider.</param>
/// <param name="InstalmentDueDate">The reported due date for the instalment.</param>
/// <param name="InstalmentDueAmount">The amount of the instalment due on the reported due date.</param>
/// <param name="AmountDue">The total amount due as reported by the provider.</param>
/// <param name="PaymentsReceived">The total payments received during the statement period.</param>
/// <param name="Interest">The interest reported for the statement period.</param>
/// <param name="Fees">The fees levied during the statement period.</param>
/// <param name="OpeningBalance">The capital balance brought forward at the start of the statement period.</param>
public sealed record ZInCarFinanceStatement(
    int Id, int AccountId, int? DocumentId, string VehicleDescription, string? RegistrationNumber,
    DateTime StatementDate, DateTime PeriodStart, DateTime PeriodEnd, DateTime CommencedOn, DateTime ExpiryDate,
    int OriginalTermMonths, int RemainingInstalments, decimal OriginalCapital, decimal OutstandingCapital,
    decimal ActualContractBalance, decimal InstalmentAmount, string Frequency, decimal BalloonResidual,
    decimal AdvanceAmount, decimal ArrearAmount, DateTime InstalmentDueDate, decimal InstalmentDueAmount,
    decimal AmountDue, decimal PaymentsReceived, decimal Interest, decimal Fees, decimal OpeningBalance);
