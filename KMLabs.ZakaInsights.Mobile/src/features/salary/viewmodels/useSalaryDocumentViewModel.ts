import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { readProtectedDocument } from '../../documents/services/documentAccess';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import { PaySlip } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { shareNativePayslipPdf } from '../services/nativePayslipShare';
import { SalaryApiError } from '../services/SalaryApiClient';

type DocumentState =
  | { kind: 'ready'; bytes: ArrayBuffer }
  | { kind: 'missing' | 'password' };

export function useSalaryDocumentViewModel(client: ISalaryApiClient, paySlip: PaySlip, passwordClient: Pick<IUploadsApiClient, 'getDocumentPasswordStatus'>) {
  const sharing = useRef(false);
  const [isSharing, setSharing] = useState(false);
  const [shareError, setShareError] = useState<string | null>(null);
  const { id, provider, salaryMonth, documentId } = paySlip;

  const load = useCallback(async (signal: AbortSignal): Promise<DocumentState> => {
    if (documentId === null || !Number.isSafeInteger(documentId) || documentId < 1) return { kind: 'missing' };
    try {
      const result = await readProtectedDocument(passwordClient, signal, () => client.getPaySlipDocument(documentId, signal));
      return result.kind === 'ready' ? { kind: 'ready', bytes: result.data } : result;
    } catch (error) {
      if (error instanceof SalaryApiError) {
        if (error.statusCode === 404) return { kind: 'missing' };
        if (error.documentPasswordRequired) return { kind: 'password' };
      }
      throw error;
    }
  }, [client, documentId, passwordClient]);

  const state = useLoadBoundary(`salary-document:${provider}:${id}:${salaryMonth}:${documentId}`, load);
  const canShare = state.data?.kind === 'ready' && state.activity === 'idle' && state.failure === null && !isSharing;

  async function share() {
    if (!canShare || sharing.current || state.data?.kind !== 'ready') return;
    sharing.current = true;
    setSharing(true);
    setShareError(null);
    try {
      const result = await shareNativePayslipPdf(state.data.bytes);
      if (result === 'unsupported') setShareError('Sharing isn’t available on this device.');
      if (result === 'failed') setShareError('Couldn’t share the original PDF. Try again.');
    } catch (error) {
      setShareError(errorMessageOf(error, 'Couldn’t share the original PDF. Try again.'));
    } finally {
      sharing.current = false;
      setSharing(false);
    }
  }

  return { state, isSharing, shareError, clearShareError: () => setShareError(null), canShare, share };
}
