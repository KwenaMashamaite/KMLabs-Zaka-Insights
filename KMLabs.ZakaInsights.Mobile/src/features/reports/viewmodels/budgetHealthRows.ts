import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';

export const budgetHealthStatuses: { key: BudgetReportStatus; label: string }[] = [
  { key: 'Overspending', label: 'Overspending' }, { key: 'DoingOkay', label: 'Going well' },
  { key: 'TargetNotMet', label: 'Targets not met' }, { key: 'Underspending', label: 'Underspending' },
];

export type BudgetHealthResult = BudgetReportItem & { impact: number };

export function budgetHealthRows(rows: BudgetReportItem[], status: BudgetReportStatus,
  readStatus: (value: BudgetReportItem['status']) => BudgetReportStatus | undefined): BudgetHealthResult[] {
  return rows.filter((row) => readStatus(row.status) === status)
    .map((row) => ({ ...row, impact: Math.abs(row.variance) }))
    .sort((a, b) => b.impact - a.impact || a.name.localeCompare(b.name));
}

export function budgetHealthChartRows(rows: BudgetReportItem[], status: BudgetReportStatus,
  readStatus: (value: BudgetReportItem['status']) => BudgetReportStatus | undefined, limit = 12): BudgetHealthResult[] {
  return rows.filter((row) => readStatus(row.status) === status && Number.isFinite(row.variance))
    .map((row) => ({
      ...row,
      impact: status === 'Overspending' || (status === 'DoingOkay' && row.isMinimumAmount)
        ? Math.max(row.variance, 0) : Math.abs(Math.min(row.variance, 0)),
    }))
    .sort((a, b) => b.impact - a.impact || a.name.localeCompare(b.name))
    .slice(0, limit);
}

export function budgetHealthChartLabel(status: BudgetReportStatus, current: boolean) {
  switch (status) {
    case 'Overspending': return 'Overspend';
    case 'DoingOkay': return current ? 'Healthy remaining' : 'Under target';
    case 'TargetNotMet': return 'Target shortfall';
    case 'Underspending': return 'Underused';
  }
}
