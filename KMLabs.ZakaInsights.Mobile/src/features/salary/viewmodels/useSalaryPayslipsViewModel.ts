import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { allSalaryProviders, filterPaySlips, payslipProviders } from './salaryPayslipList';

export { formatCurrency, formatSalaryMonth } from './salaryPayslipList';

export function useSalaryPayslipsViewModel(client: ISalaryApiClient) {
  const [selectedProvider, setSelectedProvider] = useWorkspacePosition('payslipsProvider', allSalaryProviders);
  const [search, setSearch] = useWorkspacePosition('payslipsSearch', '');
  const load = useCallback((signal: AbortSignal) => client.getPaySlips(signal), [client]);
  const state = useLoadBoundary('salary-payslips', load);
  const providers = useMemo(() => payslipProviders(state.data ?? []), [state.data]);
  const filteredPaySlips = useMemo(() => filterPaySlips(state.data ?? [], selectedProvider, search), [search, selectedProvider, state.data]);

  return { state, filteredPaySlips, providers, search, selectedProvider, setSearch, setSelectedProvider };
}
