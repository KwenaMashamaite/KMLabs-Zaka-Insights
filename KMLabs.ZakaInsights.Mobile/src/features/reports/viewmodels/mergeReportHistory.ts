import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';

export interface ReportHistoryPage {
  rows: BudgetReportHistoryRow[];
  total: number;
  offset: number;
}

export const reportHistoryKey = (row: BudgetReportHistoryRow) => row.budgetId + ':' + row.month.slice(0, 10);

export function mergeReportHistory(previous: ReportHistoryPage | undefined, offsets: { history: BudgetReportHistoryRow[]; historyTotalCount: number }) {
  const rows = new Map((previous?.rows ?? []).map((row) => [reportHistoryKey(row), row]));
  for (const row of offsets.history) if (!rows.has(reportHistoryKey(row))) rows.set(reportHistoryKey(row), row);
  return {
    rows: [...rows.values()].sort((a, b) => b.periodStartDate.localeCompare(a.periodStartDate) || b.budgetId - a.budgetId),
    total: offsets.historyTotalCount,
    offset: (previous?.offset ?? 0) + offsets.history.length,
  };
}
