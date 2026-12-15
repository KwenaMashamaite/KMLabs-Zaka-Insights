export interface InsightsLoanOverview {
  totalDebt: number;
  categories: Array<{ category: string; displayName: string; amountOwed: number; percentage: number }>;
}
