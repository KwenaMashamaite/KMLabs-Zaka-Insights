import { useCallback, useState } from 'react';
import { SalaryBreakdownBasis, SalaryLineItemView } from '../models/SalaryApiTypes';
import { PaySlip } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';

export interface SalaryPayslipDetailsViewModel {
  activeLineItemView: SalaryLineItemView;
  breakdownBasis: SalaryBreakdownBasis;
  error: string | null;
  isActionsVisible: boolean;
  isDeleteVisible: boolean;
  isDeleting: boolean;
  closeActions: () => void;
  closeDelete: () => void;
  deletePaySlip: () => Promise<boolean>;
  openActions: () => void;
  openDelete: () => void;
  setBreakdownBasis: (basis: SalaryBreakdownBasis) => void;
  setLineItemView: (view: SalaryLineItemView) => void;
}

export function useSalaryPayslipDetailsViewModel(client: ISalaryApiClient, paySlip: PaySlip): SalaryPayslipDetailsViewModel {
  const [activeLineItemView, setLineItemView] = useState<SalaryLineItemView>('ctc');
  const [breakdownBasis, setBreakdownBasis] = useState<SalaryBreakdownBasis>('ctc');
  const [isActionsVisible, setActionsVisible] = useState(false);
  const [isDeleteVisible, setDeleteVisible] = useState(false);
  const [isDeleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const deletePaySlip = useCallback(async () => {
    if (isDeleting) {
      return false;
    }

    setDeleting(true);
    setError(null);

    try {
      await client.deletePaySlip(paySlip.id, new AbortController().signal);
      return true;
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'The payslip could not be deleted.');
      return false;
    } finally {
      setDeleting(false);
    }
  }, [client, isDeleting, paySlip.id]);

  const closeActions = useCallback(() => setActionsVisible(false), []);
  const closeDelete = useCallback(() => setDeleteVisible(false), []);
  const openActions = useCallback(() => {
    setError(null);
    setActionsVisible(true);
  }, []);
  const openDelete = useCallback(() => {
    setError(null);
    setActionsVisible(false);
    setDeleteVisible(true);
  }, []);

  return {
    activeLineItemView,
    breakdownBasis,
    closeActions,
    closeDelete,
    deletePaySlip,
    error,
    isActionsVisible,
    isDeleteVisible,
    isDeleting,
    openActions,
    openDelete,
    setBreakdownBasis,
    setLineItemView,
  };
}
