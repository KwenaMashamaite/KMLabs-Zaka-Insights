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

const formatCreditDate = (format: Intl.DateTimeFormat, date: Date) => format.format(date).replace(/^0(?=\d )/, '');
const statementDateFormat = new Intl.DateTimeFormat('en-ZA', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
});

export function creditDateLabel(value: string): string {
  const date = new Date(value.slice(0, 10) + 'T00:00:00Z');
  return Number.isFinite(date.getTime()) ? formatCreditDate(statementDateFormat, date) : 'Date unavailable';
}

export function creditRangeLabel(range: CreditDateRange, exact = false): string {
  const start = new Date(range.from + 'T00:00:00Z');
  const end = new Date(range.to + 'T00:00:00Z');
  if (![start, end].every((date) => Number.isFinite(date.getTime()))) return 'Selected period';
  const parts: Intl.DateTimeFormatOptions = { month: 'short', day: exact ? 'numeric' : undefined, timeZone: 'UTC' };
  const short = new Intl.DateTimeFormat('en-ZA', parts);
  const full = new Intl.DateTimeFormat('en-ZA', { ...parts, year: 'numeric' });
  if (exact ? range.from === range.to : range.from.slice(0, 7) === range.to.slice(0, 7)) return formatCreditDate(full, end);
  return formatCreditDate(start.getUTCFullYear() === end.getUTCFullYear() ? short : full, start) + ' – ' + formatCreditDate(full, end);
}
