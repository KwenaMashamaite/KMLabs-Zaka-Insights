import type { AppArtworkName } from '../../../shared/components/AppArtwork';
import type { BudgetItem } from '../models/BudgetItem';
import type { ThemeMode } from '../../../theme/ThemeMode';
import { budgetSpendRows, type SpendView } from './budgetWorkspaceData';

export const spendOptions = [
  { value: 'actual', label: 'Actual spend', description: 'See what you spent by category.', icon: 'wallet' },
  { value: 'budgeted', label: 'Budgeted spend', description: 'See how you allocated your budget.', icon: 'budgets' },
  { value: 'expectations', label: 'Budget expectations', description: 'Compare actual spending with targets.', icon: 'chart' },
] as const satisfies ReadonlyArray<{ value: SpendView; label: string; description: string; icon: AppArtworkName }>;

// Paired light and dark inks keep chart labels legible on the existing app surfaces.
const palette = [
  ['#14806b', '#59c7ad'], ['#935b1d', '#f3c08a'], ['#aa4c44', '#f39a91'],
  ['#3f65a1', '#9abaf0'], ['#75509b', '#c6a5e5'], ['#60772d', '#b6cf78'],
  ['#23718a', '#78c5df'], ['#925217', '#edaf72'], ['#24787a', '#83d0cf'],
  ['#6355a5', '#b6acf0'], ['#985176', '#e0a8c6'], ['#50628f', '#9eadd8'],
  ['#746647', '#d1c6a7'], ['#806908', '#e6cf71'], ['#52616a', '#aab4ba'],
  ['#995666', '#dc9fac'],
] as const;
export function breakdownPaletteColor(index: number, theme: ThemeMode): string {
  return palette[index % palette.length][theme === 'dark' ? 1 : 0];
}

const categoryColors: Readonly<Record<string, number>> = {
  rent: 0, savings: 1, investments: 1, 'debt-repayment': 2, loan: 2, dining: 3, restaurant: 3, takeaways: 3,
  family: 4, groceries: 5, transportation: 6, transport: 6, subscriptions: 7, internet: 8,
  entertainment: 9, clothing: 10, clothes: 10, 'bank-fees': 11, household: 12, electricity: 13, utilities: 13,
  'personal-care': 15,
};

function categoryColor(icon: string | undefined, key: string, theme: ThemeMode): string {
  const fallback = Array.from(key).reduce((hash, letter) => (hash * 31 + letter.charCodeAt(0)) >>> 0, 0);
  const index = icon && Object.hasOwn(categoryColors, icon) ? categoryColors[icon] : fallback % palette.length;
  return breakdownPaletteColor(index, theme);
}

export function breakdownData(items: BudgetItem[], mode: SpendView, remaining: number, theme: ThemeMode) {
  const icons = new Map(items.map((item) => [String(item.id), item.icon]));
  const rows = budgetSpendRows(items, mode, remaining).map((row) => {
    const icon = icons.get(row.key) ?? (row.key === 'remaining' ? 'cash' : undefined);
    return { ...row, icon, color: categoryColor(icon, row.key, theme) };
  });
  const total = rows.reduce((sum, row) => sum + Math.max(0, row.amount), 0);
  const targetTotal = rows.reduce((sum, row) => sum + (row.target ?? 0), 0);
  const largest = rows.reduce((max, row) => Math.max(max, row.amount, mode === 'expectations' ? row.target ?? 0 : 0), 0);
  const step = largest > 0 ? 10 ** (Math.floor(Math.log10(largest)) - 1) : 1;
  const maximum = largest > 0 ? Math.ceil(largest / step) * step : 1;
  return { rows, total, targetTotal, maximum };
}

export type BreakdownRow = ReturnType<typeof breakdownData>['rows'][number];

export function ringParts(rows: readonly BreakdownRow[], value: 'amount' | 'target', total: number) {
  let drawn = 0;
  return total <= 0 ? [] : rows.flatMap((row) => {
    const fraction = Math.max(0, row[value] ?? 0) / total;
    if (fraction <= 0) return [];
    const start = drawn;
    drawn += fraction;
    return [{ ...row, fraction, start }];
  });
}

export function targetDifference(actual: number, target: number | null) {
  if (target === null) return undefined;
  const cents = Math.round(actual * 100) - Math.round(target * 100);
  return { amount: Math.abs(cents) / 100, status: cents > 0 ? 'over' : cents < 0 ? 'under' : 'at' } as const;
}
