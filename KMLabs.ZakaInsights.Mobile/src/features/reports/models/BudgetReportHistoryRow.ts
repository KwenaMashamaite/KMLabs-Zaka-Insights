import type { BudgetReportItem } from './BudgetReportItem';

export interface BudgetReportHistoryRow {
  budgetId: number;
  month: string;
  periodStartDate: string;
  periodEndDate: string;
  target: number;
  spent: number;
  variance: number;
  usagePercent: number;
  budgetCount: number;
  status: BudgetReportItem['status'];
}
