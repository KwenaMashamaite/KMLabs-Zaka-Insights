import { useCallback, useMemo } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface TransactionActionsViewModel {
  title: string;
  effectiveDescription: string;
  effectiveCategory: string;
  amount: number;
  isLoading: boolean;
  error: string | null;
  revertDescription: () => Promise<boolean>;
  revertCategory: () => Promise<boolean>;
}

export function useTransactionActionsViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): TransactionActionsViewModel {
  const request = useTransactionRequestState();
  const revertDescription = useCallback(async () => {
    const result = await request.run(async (signal) => {
      await client.removeDescriptionOverride(transaction.provider, transaction.id, false, signal);
      return true;
    });
    return result === true;
  }, [client, request.run, transaction.id, transaction.provider]);
  const revertCategory = useCallback(async () => {
    const result = await request.run(async (signal) => {
      await client.removeCategoryOverride(transaction.provider, transaction.id, false, signal);
      return true;
    });
    return result === true;
  }, [client, request.run, transaction.id, transaction.provider]);

  return useMemo(() => ({
    title: transaction.nameOverride || transaction.description,
    effectiveDescription: transaction.nameOverride || transaction.description,
    effectiveCategory: transaction.categoryOverride || transaction.category,
    amount: Math.abs(transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0),
    isLoading: request.isLoading,
    error: request.error,
    revertDescription,
    revertCategory,
  }), [request.error, request.isLoading, revertCategory, revertDescription, transaction]);
}
