import type { AnnualSalaryMetric, AnnualSalaryRow } from './salaryPayslipDetails.ts';

export type AnnualMetricFilter = AnnualSalaryMetric | 'all';

export interface AnnualSalaryFilters {
  provider: string;
  metric: AnnualMetricFilter;
}

export const defaultAnnualSalaryFilters: AnnualSalaryFilters = { provider: 'All', metric: 'all' };

export const annualMetrics = [
  { id: 'ctc', label: 'CTC' },
  { id: 'bonus', label: 'Bonus' },
  { id: 'gross', label: 'Gross' },
  { id: 'deductions', label: 'Deductions' },
  { id: 'nett', label: 'Take-home' },
] as const satisfies readonly { id: AnnualSalaryMetric; label: string }[];

export function annualMetricFilterLabel(metric: AnnualMetricFilter): string {
  return metric === 'all' ? 'All metrics' : annualMetrics.find(({ id }) => id === metric)?.label ?? 'All metrics';
}

export function annualSalaryFiltersChanged(a: AnnualSalaryFilters, b: AnnualSalaryFilters): boolean {
  return a.provider !== b.provider || a.metric !== b.metric;
}

export function presentAnnualSalary(rows: readonly AnnualSalaryRow[], metric: AnnualMetricFilter) {
  const first = rows[0];
  const latest = rows.at(-1);
  const headline = metric === 'all' ? 'nett' : metric;
  return {
    period: first && latest && first.year !== latest.year ? `${first.year} – ${latest.year}` : latest?.year ?? 'All years',
    latest,
    headline: headline === 'nett' ? 'take-home pay' : headline === 'ctc' ? 'CTC' : headline === 'gross' ? 'gross pay' : headline,
    amount: latest?.[headline],
    metrics: metric === 'all' ? annualMetrics : annualMetrics.filter(({ id }) => id === metric),
  };
}
