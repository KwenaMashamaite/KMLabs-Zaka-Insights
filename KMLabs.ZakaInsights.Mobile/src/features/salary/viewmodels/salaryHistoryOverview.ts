import type { SalaryHistoryMetric } from '../models/SalaryHistoryMetric';
import type { SalaryHistoryPoint } from '../models/SalaryHistoryPoint';

const metrics = [
  { id: 'ctc', label: 'CTC' },
  { id: 'gross', label: 'Gross pay' },
  { id: 'nett', label: 'Take-home pay' },
  { id: 'deductions', label: 'Deductions' },
] as const;

export function salaryOverviewMetrics(metric: SalaryHistoryMetric) {
  return metric === 'all' ? metrics : metrics.filter(({ id }) => metric === id);
}

export function salaryOverviewMonths(points: SalaryHistoryPoint[], observed: SalaryHistoryPoint[]) {
  const actual = new Map(observed.map((point) => [point.month, point]));
  return points.map(({ month }) => ({ month, actual: actual.get(month) }));
}

export function groupSalaryOverviewYears<T extends { month: string }>(months: T[]) {
  const years = new Map<string, T[]>();
  for (const month of months) {
    const year = month.month.slice(0, 4);
    const entries = years.get(year) ?? [];
    entries.push(month);
    years.set(year, entries);
  }
  return [...years].map(([year, months]) => ({ year, months }));
}

export function salaryMonthLabel(month: string, long = false, year = false) {
  return new Date(month).toLocaleDateString('en-ZA', {
    month: long ? 'long' : 'short', year: year ? 'numeric' : undefined, timeZone: 'UTC',
  });
}

export function salaryOverviewRange(points: SalaryHistoryPoint[]) {
  const first = points[0]?.month;
  const last = points.at(-1)?.month;
  if (!first || !last) return undefined;
  if (first === last) return salaryMonthLabel(first, true, true);
  return `${salaryMonthLabel(first, false, first.slice(0, 4) !== last.slice(0, 4))} – ${salaryMonthLabel(last, false, true)}`;
}

export function latestSalaryChange(observed: SalaryHistoryPoint[]) {
  const latest = observed.at(-1);
  if (!latest) return undefined;
  const previous = observed.at(-2);
  const cents = (value: number) => Math.sign(value) * Math.round((Math.abs(value) + Number.EPSILON) * 100);
  return { latest, previous, delta: previous ? (cents(latest.nett) - cents(previous.nett)) / 100 : undefined };
}
