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
