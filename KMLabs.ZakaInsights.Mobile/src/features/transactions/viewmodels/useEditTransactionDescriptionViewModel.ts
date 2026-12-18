import { useCallback, useRef, useState } from 'react';
import { classifyLoadFailure, LoadFailure } from '../../../shared/feedback/LoadController';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { saveTransactionDescription } from './transactionDescriptionOperations';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface EditTransactionDescriptionViewModel {
  description: string;
  applyToMatching: boolean;
  isLoading: boolean;
  canSave: boolean;
  validationError: string | null;
  failure: LoadFailure | null;
  setDescription: (value: string) => void;
  setApplyToMatching: (value: boolean) => void;
  save: () => Promise<TransactionRecord | undefined>;
}

export function useEditTransactionDescriptionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): EditTransactionDescriptionViewModel {
  const [description, setDescription] = useState(transaction.descriptionOverride || transaction.description);
  const [applyToMatching, setApplyToMatching] = useState(false);
  const [validationError, setValidationError] = useState<string | null>(null);
  const [failure, setFailure] = useState<LoadFailure | null>(null);
  const saving = useRef(false);
  const request = useTransactionRequestState();
  const currentDescription = (transaction.descriptionOverride || transaction.description).trim();
  const trimmed = description.trim();
  const canSave = !request.isLoading && Boolean(trimmed && (trimmed !== currentDescription || applyToMatching));

  const save = useCallback(async () => {
    if (saving.current || !canSave) {
      return undefined;
    }

    setFailure(null);
    if (!description.trim()) {
      setValidationError('Description is required.');
      return undefined;
    }

    setValidationError(null);
    saving.current = true;
    try {
      const result = await request.run(async (signal) => {
        try {
          return await saveTransactionDescription(client, transaction, description, applyToMatching, signal);
        } catch (error) {
          if (!signal.aborted) {
            setFailure(classifyLoadFailure(error));
          }
          throw error;
        }
      });
      return result;
    } finally {
      saving.current = false;
    }
  }, [applyToMatching, canSave, client, description, request.run, transaction]);

  return {
    description,
    applyToMatching,
    isLoading: request.isLoading,
    canSave,
    validationError,
    failure,
    setDescription: (value: string) => { setValidationError(null); setFailure(null); setDescription(value); },
    setApplyToMatching,
    save,
  };
}
