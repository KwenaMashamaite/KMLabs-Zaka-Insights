import type { PaySlip } from '../models/PaySlip';
import type { SalaryHistoryMetric } from '../models/SalaryHistoryMetric';
import type { SalaryHistoryPeriod } from '../models/SalaryHistoryPeriod';
import type { SalaryHistoryPoint } from '../models/SalaryHistoryPoint';

export const salaryHistoryMetrics: Array<{ id: SalaryHistoryMetric; label: string }> = [
  { id: 'all', label: 'All' }, { id: 'ctc', label: 'CTC' }, { id: 'gross', label: 'Gross' },
  { id: 'nett', label: 'Nett' }, { id: 'deductions', label: 'Deductions' },
];

export const salaryHistoryPeriods: Array<{ id: SalaryHistoryPeriod; label: string }> = [
  { id: '3months', label: 'Last 3 months' }, { id: '6months', label: 'Last 6 months' },
  { id: '12months', label: 'Last 12 months' }, { id: 'alltime', label: 'All time' },
  { id: 'custom', label: 'Custom date range' },
];

export interface SalaryHistoryFilters {
  provider: string;
  period: SalaryHistoryPeriod;
  metric: SalaryHistoryMetric;
  from: string;
  to: string;
}

export function initialSalaryHistoryFilters(today = new Date()): SalaryHistoryFilters {
  const from = new Date(Date.UTC(today.getUTCFullYear(), today.getUTCMonth() - 5, 1)).toISOString().slice(0, 10);
  return { provider: 'All', period: '6months', metric: 'all', from, to: today.toISOString().slice(0, 10) };
}

export function validateHistoryDates(from: string, to: string): string | undefined {
  const valid = (value: string) => {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
    const date = new Date(value + 'T00:00:00Z');
    return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === value;
  };
  if (!valid(from) || !valid(to)) return 'Choose valid start and end dates.';
  if (from > to) return 'The start date can’t be after the end date.';
}

function monthIndex(value: string): number {
  const match = /^(\d{4})-(0[1-9]|1[0-2])/.exec(value);
  return match ? Number(match[1]) * 12 + Number(match[2]) - 1 : NaN;
}

function blankPoint(index: number): SalaryHistoryPoint {
  const year = String(Math.floor(index / 12)).padStart(4, '0');
  const month = String(index % 12 + 1).padStart(2, '0');
  return { month: `${year}-${month}-01T00:00:00.000Z`, ctc: 0, gross: 0, nett: 0, deductions: 0 };
}

export function buildSalaryHistory(paySlips: PaySlip[], filters: SalaryHistoryFilters) {
  const monthly = new Map<number, SalaryHistoryPoint>();
  for (const paySlip of paySlips) {
    if (filters.provider !== 'All' && paySlip.provider.toLowerCase() !== filters.provider.toLowerCase()) continue;
    const month = monthIndex(paySlip.salaryMonth);
    if (!Number.isFinite(month)) continue;
    const point = monthly.get(month) ?? blankPoint(month);
    point.ctc += paySlip.costToCompany;
    point.gross += paySlip.grossPay;
    point.nett += paySlip.nettPay;
    point.deductions += paySlip.totalDeductions;
    monthly.set(month, point);
  }

  const months = [...monthly.keys()].sort((a, b) => a - b);
  if (months.length === 0) return { points: [], observed: [], latest: undefined };
  let start = months[0];
  let end = months[months.length - 1];
  if (filters.period === '3months') start = end - 2;
  if (filters.period === '6months') start = end - 5;
  if (filters.period === '12months') start = end - 11;
  if (filters.period === 'custom') {
    if (validateHistoryDates(filters.from, filters.to)) return { points: [], observed: [], latest: undefined };
    start = Math.max(start, monthIndex(filters.from));
    end = Math.min(end, monthIndex(filters.to));
  }

  const available = months.filter((month) => month >= start && month <= end);
  if (!available.length) return { points: [], observed: [], latest: undefined };
  const points: SalaryHistoryPoint[] = [];
  for (let index = start; index <= end; index += 1) points.push(monthly.get(index) ?? blankPoint(index));
  return { points, observed: available.flatMap((index) => monthly.get(index) ?? []), latest: monthly.get(available[available.length - 1]) };
}

/** Compare actual imported salary months, never zero-filled chart intervals. */
export function buildSalaryIncrease(paySlips: PaySlip[], filters: SalaryHistoryFilters) {
  const scoped = filters.period === 'custom'
    ? paySlips.filter(({ salaryMonth }) => salaryMonth.slice(0, 10) >= filters.from && salaryMonth.slice(0, 10) <= filters.to)
    : paySlips;
  const { observed } = buildSalaryHistory(scoped, filters);
  if (observed.length < 2) return undefined;
  return { earlier: observed[0], later: observed[observed.length - 1] };
}

/** Previous salary of zero cannot produce a meaningful percentage. */
export function salaryIncreaseDelta(earlier: number, later: number) {
  const delta = later - earlier;
  return { delta, percentage: earlier === 0 ? undefined : delta / earlier * 100 };
}

export function salaryChartDomain(points: SalaryHistoryPoint[], metrics: Array<Exclude<SalaryHistoryMetric, 'all'>>) {
  let min = 0;
  let max = 0;
  for (const point of points) for (const metric of metrics) {
    min = Math.min(min, point[metric]);
    max = Math.max(max, point[metric]);
  }
  return { min, max: max > min ? max : min + 1 };
}
