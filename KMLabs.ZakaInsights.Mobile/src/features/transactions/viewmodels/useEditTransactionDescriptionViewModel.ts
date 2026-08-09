import { useCallback, useState } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface EditTransactionDescriptionViewModel {
  description: string;
  applyToMatching: boolean;
  isLoading: boolean;
  error: string | null;
  setDescription: (value: string) => void;
  setApplyToMatching: (value: boolean) => void;
  save: () => Promise<boolean>;
}

export function useEditTransactionDescriptionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): EditTransactionDescriptionViewModel {
  const [description, setDescription] = useState(transaction.descriptionOverride || transaction.nameOverride || transaction.description);
  const [applyToMatching, setApplyToMatching] = useState(false);
  const [validationError, setValidationError] = useState<string | null>(null);
  const request = useTransactionRequestState();

  const save = useCallback(async () => {
    if (!description.trim()) {
      setValidationError('Description is required.');
      return false;
    }

    setValidationError(null);
    const result = await request.run(async (signal) => {
      await client.updateDescriptionOverride(transaction.provider, transaction.id, {
        description: description.trim(),
        applyToMatchingTransactions: applyToMatching,
      }, signal);
      return true;
    });
    return result === true;
  }, [applyToMatching, client, description, request.run, transaction.id, transaction.provider]);

  return { description, applyToMatching, isLoading: request.isLoading, error: validationError ?? request.error, setDescription: (value: string) => { setValidationError(null); setDescription(value); }, setApplyToMatching, save };
}
