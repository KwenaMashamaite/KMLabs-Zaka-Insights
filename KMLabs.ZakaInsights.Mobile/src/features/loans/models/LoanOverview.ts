export interface LoanOverview {
  totalDebt: number;
  categories: { category: string; displayName: string; amountOwed: number; percentage: number }[];
}
