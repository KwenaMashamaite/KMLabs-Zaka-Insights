import type { SalaryHistoryMetric } from '../models/SalaryHistoryMetric';
import type { SalaryHistoryPoint } from '../models/SalaryHistoryPoint';
import { salaryIncreaseDelta } from './salaryHistorySeries';
import { salaryOverviewMetrics } from './salaryHistoryOverview';
import { formatCurrency } from './salaryPayslipList';

const percent = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1, signDisplay: 'exceptZero' });

export function salaryIncreasePresentation(earlier: SalaryHistoryPoint, later: SalaryHistoryPoint, metric: SalaryHistoryMetric) {
  const metrics = salaryOverviewMetrics(metric).map(({ id, label }) => {
    const { delta, percentage } = salaryIncreaseDelta(earlier[id], later[id]);
    const sign = Math.abs(delta) < 0.005 ? '' : delta > 0 ? '+' : '−';
    const trend = sign === '+' ? 'increase' : sign ? 'decrease' : 'unchanged';
    const tone = trend === 'unchanged' ? 'neutral' : (id === 'deductions' ? delta < 0 : delta > 0) ? 'success' : 'error';
    return {
      id,
      label: id === 'ctc' ? 'Cost to company' : label,
      chartLabel: id === 'nett' ? 'Take-home' : label,
      before: earlier[id],
      after: later[id],
      amount: sign + formatCurrency(Math.abs(delta)),
      percentage: percentage === undefined ? undefined : percent.format(percentage / 100),
      trend,
      tone,
    } as const;
  });
  return { metrics, headline: metrics.find(({ id }) => id === 'nett') ?? metrics[0] };
}
