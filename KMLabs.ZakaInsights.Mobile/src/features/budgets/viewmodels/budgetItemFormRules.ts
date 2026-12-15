import type { BudgetAmountEntryMode } from '../models/BudgetAmountEntryMode';

export function roundBudgetAmount(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

export function resolveBudgetAmount(mode: BudgetAmountEntryMode, amount: string, percentage: string, available: number): number {
  const value = Number(mode === 'amount' ? amount : percentage);
  if (!Number.isFinite(value) || value <= 0 || (mode === 'percentage' && value > 100)) return 0;
  return roundBudgetAmount(mode === 'percentage' ? value * available / 100 : value);
}

export function validateItemDates(from: string, to: string, periodStart: string, periodEnd: string): string | undefined {
  const isCalendarDate = (value: string) => {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
    const parsed = new Date(value + 'T00:00:00Z');
    return Number.isFinite(parsed.getTime()) && parsed.toISOString().slice(0, 10) === value;
  };
  if (!isCalendarDate(from) || !isCalendarDate(to)) return 'Choose valid start and end dates.';
  if (from > to) return 'Start date must not be after the end date.';
  if (from < periodStart.slice(0, 10) || to > periodEnd.slice(0, 10)) return 'Dates must be inside this budget period.';
}

export type ComponentTreatment = 'include' | 'exclude' | 'neither';

export function applyComponentTreatment(id: number, treatment: ComponentTreatment, included: number[], excluded: number[]) {
  return {
    included: treatment === 'include' ? [...included.filter((value) => value !== id), id] : included.filter((value) => value !== id),
    excluded: treatment === 'exclude' ? [...excluded.filter((value) => value !== id), id] : excluded.filter((value) => value !== id),
  };
}
