export type BudgetReportStatus = 'Overspending' | 'DoingOkay' | 'TargetNotMet' | 'Underspending';

export interface BudgetReportItem {
  budgetItemId: number;
  name: string;
  target: number;
  spent: number;
  variance: number;
  usagePercent: number;
  status: BudgetReportStatus | number;
  isMinimumAmount: boolean;
  basis: string;
}
