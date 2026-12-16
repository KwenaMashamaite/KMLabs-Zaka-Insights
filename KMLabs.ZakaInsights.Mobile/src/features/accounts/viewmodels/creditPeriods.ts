import type { CreditUtilization } from '../models/CreditUtilization';

export interface CreditDateRange { from: string; to: string }

const dayKey = (value: Date) => [value.getFullYear(), String(value.getMonth() + 1).padStart(2, '0'), String(value.getDate()).padStart(2, '0')].join('-');

export function creditPreset(months: 3 | 6 | 12, today = new Date()): CreditDateRange {
  return { from: dayKey(new Date(today.getFullYear(), today.getMonth() - months + 1, 1)), to: dayKey(today) };
}

export function validCreditRange(range: CreditDateRange, today = new Date()): boolean {
  return /^\d{4}-\d{2}-\d{2}$/.test(range.from) && /^\d{4}-\d{2}-\d{2}$/.test(range.to)
    && range.from <= range.to && range.to <= dayKey(today);
}

export function creditMonthlyPoints(value: CreditUtilization, range: CreditDateRange): CreditUtilization {
  const latest = new Map<string, CreditUtilization['points'][number]>();
  for (const point of value.points) {
    const date = point.date.slice(0, 10);
    if (date < range.from || date > range.to) continue;
    const month = date.slice(0, 7);
    const previous = latest.get(month);
    if (!previous || point.date > previous.date) latest.set(month, point);
  }
  return { ...value, points: [...latest.values()].sort((first, next) => first.date.localeCompare(next.date)) };
}

export function peakCreditPeriod(value: CreditUtilization): number | undefined {
  return value.points.reduce<number | undefined>((peak, point) => {
    const percent = Number.isFinite(point.utilizedAmount) && Number.isFinite(point.creditLimit) && point.creditLimit > 0
      ? point.utilizedAmount / point.creditLimit * 100 : undefined;
    return percent === undefined ? peak : peak === undefined ? percent : Math.max(peak, percent);
  }, undefined);
}
