import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { TransactionSummary } from '../../transactions/models/TransactionSummary';

const flows = ['money in', 'money out', 'fees'] as const;
type FlowTotals = Record<(typeof flows)[number], number>;

export function insightCategoryRows(summaries: TransactionSummary[]) {
  const rows = new Map<string, FlowTotals>();
  for (const summary of summaries) {
    const flow = flows.find((name) => summary.name.toLowerCase() === name);
    if (!flow || !Array.isArray(summary.items)) continue;
    for (const item of summary.items) {
      if (typeof item?.name !== 'string' || !Number.isFinite(item.amount)) continue;
      const values = rows.get(item.name) ?? { 'money in': 0, 'money out': 0, fees: 0 };
      values[flow] += item.amount;
      rows.set(item.name, values);
    }
  }
  return [...rows].map(([category, totals]) => ({ category, totals }))
    .sort((a, b) => Math.abs(b.totals['money out']) - Math.abs(a.totals['money out']) || a.category.localeCompare(b.category));
}

export function insightSpendingRows(records: (TransactionRecord & { isReportable?: boolean })[]) {
  const groups = new Map<string, number>();
  for (const record of records) {
    if (record.isMatchedInternalTransfer || record.isReportable === false || record.isSplitParent
      || typeof record.moneyOut !== 'number' || !Number.isFinite(record.moneyOut)) continue;
    const name = record.nameOverride || record.descriptionOverride || record.description || 'Unnamed transaction';
    groups.set(name, (groups.get(name) ?? 0) + record.moneyOut);
  }
  const values = [...groups].map(([name, amount]) => ({ name, amount })).filter(({ amount }) => amount !== 0)
    .sort((a, b) => Math.abs(b.amount) - Math.abs(a.amount));
  const total = values.reduce((sum, item) => sum + Math.abs(item.amount), 0);
  return values.map((item) => ({ ...item, percentage: total ? Math.abs(item.amount) / total : 0 }));
}

export function aggregateInsightItems(summary?: TransactionSummary) {
  const rows = Array.isArray(summary?.items) ? summary.items.filter(({ name, amount }) => typeof name === 'string' && Number.isFinite(amount))
    .sort((a, b) => b.amount - a.amount) : [];
  const grouped = new Map<string, number>();
  rows.forEach(({ name, amount }) => { grouped.set(name || 'Uncategorised', (grouped.get(name || 'Uncategorised') ?? 0) + amount); });
  const ranked = [...grouped].map(([name, amount]) => ({ name, amount })).sort((a, b) => b.amount - a.amount);
  const size = ranked.reduce((total, row) => total + Math.abs(row.amount), 0);
  return ranked.map((row) => ({ ...row, percentage: size ? Math.abs(row.amount) / size : 0 }));
}
