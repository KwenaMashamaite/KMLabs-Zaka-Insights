export interface LoanCreditPosition {
  provider: string;
  providerName: string;
  accountName: string;
  maskedAccountNumber: string;
  creditLimit: number;
  amountOwed: number;
  availableCredit: number;
  utilizationPercent: number;
  dataThrough: string;
}

export interface LoanCreditOverview {
  combinedCreditLimit: number;
  totalOwed: number;
  availableCredit: number;
  overallUtilizationPercent: number;
  creditCards: LoanCreditPosition[];
}
