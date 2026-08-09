export interface TransactionAccount {
  provider: string;
  accountNumber: string;
  accountType: string;
  kind: string | number;
  name: string;
  currentBalance?: number | null;
  openingBalance?: number | null;
  availableBalance?: number | null;
  statementFromDate?: string | null;
  statementToDate?: string | null;
  creditLimit?: number | null;
  minimumAmountDue?: number | null;
  fullPaymentDue?: number | null;
  paymentDate?: string | null;
  noticePeriodDays?: number | null;
  creditInterestRatePercent?: number | null;
  statementMonths: string[];
  statementHistory: unknown[];
}
