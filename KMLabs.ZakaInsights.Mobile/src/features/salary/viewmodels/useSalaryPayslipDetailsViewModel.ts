import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { PaySlip, SalaryBreakdownBasis, SalaryLineItemView } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { createPayslipRemoval } from './payslipRemoval';
import { exactPayslip } from './salaryPayslipDetails';

export function useSalaryPayslipDetailsViewModel(client: ISalaryApiClient, selected: PaySlip) {
  const [activeLineItemView, setLineItemView] = useWorkspacePosition<SalaryLineItemView>('payslipPanel', 'ctc');
  const [breakdownBasis, setBreakdownBasis] = useWorkspacePosition<SalaryBreakdownBasis>('payslipBasis', 'ctc');
  const [isDeleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const removal = useRef(createPayslipRemoval());
  const deleting = useRef(false);
  const { id, provider, salaryMonth } = selected;
  const load = useCallback(async (signal: AbortSignal) =>
    exactPayslip(await client.getPaySlips(signal), { id, provider, salaryMonth }), [client, id, provider, salaryMonth]);
  const state = useLoadBoundary(`payslip:${provider}:${id}:${salaryMonth}`, load);

  async function deletePaySlip() {
    if (!state.data || state.data.id !== id || deleting.current) return false;

    deleting.current = true;
    setDeleting(true);
    setError(null);
    try {
      return await removal.current(selected, state.data, (recordId, signal) => client.deletePaySlip(recordId, signal));
    } catch (failure) {
      setError(errorMessageOf(failure, 'Couldn’t confirm that the payslip was deleted. Refresh before trying again.'));
      return false;
    } finally {
      deleting.current = false;
      setDeleting(false);
    }
  }

  return { state, activeLineItemView, breakdownBasis, deletePaySlip, error, clearError: () => setError(null),
    isDeleting, setBreakdownBasis, setLineItemView };
}
