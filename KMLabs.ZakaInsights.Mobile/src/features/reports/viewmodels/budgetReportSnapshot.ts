import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';

const serverStatuses: BudgetReportStatus[] = ['Overspending', 'DoingOkay', 'TargetNotMet', 'Underspending'];
const labels: Record<BudgetReportStatus, readonly [string, string]> = {
  Overspending: ['Needs attention', 'Overspent'],
  DoingOkay: ['On track', 'Went well'],
  TargetNotMet: ['Targets need attention', 'Targets missed'],
  Underspending: ['Room to adjust', 'Underspent'],
};

export function budgetReportStatus(status: BudgetReportItem['status']): BudgetReportStatus | undefined {
  return typeof status === 'number' ? serverStatuses[status] : serverStatuses.find((value) => value.toLowerCase() === String(status).toLowerCase());
}

export function budgetReportSnapshot(rows: BudgetReportItem[], current: boolean) {
  const sum = (field: 'target' | 'spent') => rows.reduce((total, row) => total + Math.round(row[field] * 100), 0) / 100;
  const target = sum('target');
  const spent = sum('spent');
  const find = (status: BudgetReportStatus) => rows.filter((row) => budgetReportStatus(row.status) === status);
  const exceeded = find('Overspending');
  const minimum = find('TargetNotMet');
  const under = find('Underspending');
  const status = exceeded.length ? 'Overspending' : minimum.length ? 'TargetNotMet' : under.length ? 'Underspending' : 'DoingOkay';
  return {
    target, spent, status: rows.length && rows.every((row) => budgetReportStatus(row.status)) ? status : undefined, variance: Math.round((spent - target) * 100) / 100,
    usage: target <= 0 ? (spent > 0 ? 100 : 0) : spent / target * 100,
    health: rows.length && rows.every((row) => budgetReportStatus(row.status)) ? labels[status][current ? 0 : 1] : undefined,
    priority: (minimum.length ? minimum : exceeded.length ? exceeded : under).slice(0, 5),
  };
}
