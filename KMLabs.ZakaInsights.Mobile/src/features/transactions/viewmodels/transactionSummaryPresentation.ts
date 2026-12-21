import type { LedgerGraphPoint } from './ledgerGraphSeries';
import type { LedgerGraphKind } from '../models/LedgerGraphKind';
import type { TransactionSummary } from '../models/TransactionSummary';
import { formatMoney } from './transactionFormatting';
import { ledgerSummary } from './transactionLedgerPresentation';

export function summaryTotals(summaries: TransactionSummary[]) {
  const read = (key: 'in' | 'out' | 'fees') => {
    const value = ledgerSummary(summaries, key)?.total;
    return value == null || !Number.isFinite(value) ? null : Math.abs(value);
  };
  const income = read('in');
  const spending = read('out');
  return { income, spending, fees: read('fees'), net: income == null || spending == null ? null : income - spending };
}

export function signedSummaryMoney(value: number | null) {
  return value === null || !Number.isFinite(value) || value === 0
    ? formatMoney(value)
    : (value > 0 ? '+' : '−') + formatMoney(Math.abs(value));
}

const percentLabel = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1, minimumFractionDigits: 1 });

export function categoryShare(amount: number, total: number | null) {
  if (total == null || total <= 0 || !Number.isFinite(amount)) return null;
  const fraction = Math.abs(amount) / total;
  return { percent: fraction * 100, label: fraction > 0 && fraction < 0.001 ? '<' + percentLabel.format(0.001) : percentLabel.format(fraction) };
}

export function featuredGraphPoint(kind: LedgerGraphKind, points: LedgerGraphPoint[]) {
  if (kind !== 'daily') return points.at(-1);
  return points.reduce<LedgerGraphPoint | undefined>((highest, point) =>
    !highest || point.values[0] > highest.values[0] ? point : highest, undefined);
}
