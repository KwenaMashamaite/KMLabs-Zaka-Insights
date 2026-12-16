import { useCallback, useMemo } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { formatCurrency, formatSalaryMonth, payslipProviders } from './salaryPayslipList';
import { buildSalaryHistory, salaryHistoryMetrics, SalaryHistoryFilters } from './salaryHistorySeries';

export function useSalaryHistoryViewModel(client: ISalaryApiClient, filters: SalaryHistoryFilters) {
  const load = useCallback((signal: AbortSignal) => client.getPaySlips(signal), [client]);
  const state = useLoadBoundary('salary-history', load);
  const providers = useMemo(() => payslipProviders(state.data ?? []), [state.data]);
  const { points, observed, latest } = useMemo(() => buildSalaryHistory(state.data ?? [], filters), [filters, state.data]);
  const summaryLabel = filters.metric === 'all' ? 'Salary over time' : salaryHistoryMetrics.find(({ id }) => id === filters.metric)?.label ?? '';
  const metric = filters.metric;
  const latestMetric = metric === 'all' ? 0 : points.slice().reverse().find((point) => point[metric] > 0)?.[metric] ?? 0;
  const summaryValue = filters.metric === 'all' && points.length > 0
    ? `${formatSalaryMonth(points[0].month)} – ${formatSalaryMonth(points[points.length - 1].month)}`
    : filters.metric !== 'all' && latest ? formatCurrency(latestMetric) : 'No data';
  return { state, providers, points, observed, latest, summaryLabel, summaryValue };
}
