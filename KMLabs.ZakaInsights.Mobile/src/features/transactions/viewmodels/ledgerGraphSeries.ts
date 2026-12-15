import type { LedgerGraphKind } from '../models/LedgerGraphKind';
import type { TransactionRecord } from '../models/TransactionRecord';
import type { TransactionSummary } from '../models/TransactionSummary';

export interface LedgerGraphPoint {
  label: string;
  values: number[];
}

const magnitude = (amount?: number | null) => Math.abs(amount ?? 0);
const accountKey = (row: TransactionRecord) => JSON.stringify([row.provider.toLowerCase(), row.accountNumber]);
const recordKey = (row: TransactionRecord, id: number) => JSON.stringify([row.provider.toLowerCase(), id]);

/** Keep the ledger's reporting scope: split lines carry movement; qualifying parents carry fees. */
export function ledgerGraphSeries(kind: LedgerGraphKind, rows: TransactionRecord[], summaries: TransactionSummary[]): LedgerGraphPoint[] {
  if (kind === 'income' || kind === 'spending' || kind === 'fees') {
    const aliases = { income: ['money in', 'in'], spending: ['money out', 'out'], fees: ['fees', 'fee'] }[kind];
    const summary = summaries.find(({ name }) => aliases.includes(name.trim().toLowerCase()));
    return (summary?.items ?? []).map(({ name, amount }) => ({ label: name || 'Uncategorised', values: [amount] }))
      .sort((a, b) => magnitude(b.values[0]) - magnitude(a.values[0]));
  }

  const months = new Map<string, { moneyIn: number; moneyOut: number; fees: number; count: number }>();
  const days = new Map<string, number>();
  const balances = new Map<string, Map<string, TransactionRecord>>();
  const accountsWithBalances = new Set<string>();
  const matchedParents = new Set(rows.flatMap((row) => row.isMatchedInternalTransfer && row.parentTransactionId != null
    ? [recordKey(row, row.parentTransactionId)] : []));
  for (const row of rows) {
    const day = row.date.slice(0, 10);
    if (!/^\d{4}-(0[1-9]|1[0-2])-\d{2}$/.test(day)) continue;
    const month = day.slice(0, 7);
    if (row.balance != null && Number.isFinite(row.balance) && row.accountNumber && row.parentTransactionId == null) {
      const account = accountKey(row);
      accountsWithBalances.add(account);
      const monthlyBalances = balances.get(month) ?? new Map<string, TransactionRecord>();
      const before = monthlyBalances.get(account);
      if (!before || row.date > before.date || (row.date === before.date && row.id > before.id)) monthlyBalances.set(account, row);
      balances.set(month, monthlyBalances);
    }
    if (row.isMatchedInternalTransfer) continue;
    const counts = !row.isSplitParent;
    const fees = row.parentTransactionId == null && !matchedParents.has(recordKey(row, row.id)) ? magnitude(row.fee) : 0;
    if (!counts && !fees) continue;
    const totals = months.get(month) ?? { moneyIn: 0, moneyOut: 0, fees: 0, count: 0 };
    const outgoing = counts ? magnitude(row.moneyOut) : 0;
    totals.moneyIn += counts ? magnitude(row.moneyIn) : 0;
    totals.moneyOut += outgoing;
    totals.fees += fees;
    totals.count += Number(counts);
    months.set(month, totals);
    days.set(day, (days.get(day) ?? 0) + outgoing + fees);
  }

  if (kind === 'balance') return [...balances.entries()].sort(([a], [b]) => a.localeCompare(b)).flatMap(([label, observed]) =>
    observed.size === accountsWithBalances.size
      ? [{ label, values: [[...observed.values()].reduce((total, row) => total + (row.balance ?? 0), 0)] }]
      : []);
  if (kind === 'daily') return [...days.entries()].sort(([a], [b]) => a.localeCompare(b)).map(([label, amount]) => ({ label, values: [amount] }));
  return [...months.entries()].sort(([a], [b]) => a.localeCompare(b)).flatMap(([label, { moneyIn, moneyOut, fees, count }]) => {
    if (kind === 'cash') return [{ label, values: [moneyIn, moneyOut] }];
    if (kind === 'net') return [{ label, values: [moneyIn - moneyOut] }];
    if (kind === 'volume') return [{ label, values: [count] }];
    if (kind === 'average' && count > 0) return [{ label, values: [(moneyIn + moneyOut + fees) / count] }];
    return [];
  });
}
