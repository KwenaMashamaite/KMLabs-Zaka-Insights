import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { PaySlip, SalaryBreakdownBasis, SalaryLineItemView } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { exactPayslip } from './salaryPayslipDetails';

export function useSalaryPayslipDetailsViewModel(client: ISalaryApiClient, selected: PaySlip) {
  const [activeLineItemView, setLineItemView] = useState<SalaryLineItemView>('ctc');
  const [breakdownBasis, setBreakdownBasis] = useState<SalaryBreakdownBasis>('ctc');
  const [isDeleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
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
      await client.deletePaySlip(id, new AbortController().signal);
      return true;
    } catch {
      setError('Couldn’t delete the payslip. Try again.');
      return false;
    } finally {
      deleting.current = false;
      setDeleting(false);
    }
  }

  return { state, activeLineItemView, breakdownBasis, deletePaySlip, error, clearError: () => setError(null),
    isDeleting, setBreakdownBasis, setLineItemView };
}
