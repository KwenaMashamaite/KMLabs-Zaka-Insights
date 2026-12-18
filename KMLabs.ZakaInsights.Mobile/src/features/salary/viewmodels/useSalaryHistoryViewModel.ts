import { useCallback, useMemo } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { payslipProviders } from './salaryPayslipList';
import { buildSalaryHistory, SalaryHistoryFilters } from './salaryHistorySeries';

export function useSalaryHistoryViewModel(client: ISalaryApiClient, filters: SalaryHistoryFilters) {
  const load = useCallback((signal: AbortSignal) => client.getPaySlips(signal), [client]);
  const state = useLoadBoundary('salary-history', load);
  const providers = useMemo(() => payslipProviders(state.data ?? []), [state.data]);
  const { points, observed } = useMemo(() => buildSalaryHistory(state.data ?? [], filters), [filters, state.data]);
  return { state, providers, points, observed };
}
