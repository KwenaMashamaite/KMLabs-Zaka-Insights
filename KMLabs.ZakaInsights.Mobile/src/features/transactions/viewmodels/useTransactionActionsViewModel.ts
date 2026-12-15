import { useCallback, useMemo } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { revertTransactionDescription } from './transactionDescriptionOperations';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface TransactionActionsViewModel {
  title: string;
  effectiveDescription: string;
  effectiveCategory: string;
  amount: number;
  isLoading: boolean;
  error: string | null;
  revertDescription: (applyToMatchingTransactions: boolean) => Promise<TransactionRecord | undefined>;
  revertCategory: (applyToMatchingTransactions: boolean) => Promise<boolean>;
}

export function useTransactionActionsViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): TransactionActionsViewModel {
  const request = useTransactionRequestState();
  const revertDescription = useCallback(async (applyToMatchingTransactions: boolean) => {
    const result = await request.run(async (signal) => {
      return revertTransactionDescription(client, transaction, applyToMatchingTransactions, signal);
    });
    return result;
  }, [client, request.run, transaction]);
  const revertCategory = useCallback(async (applyToMatchingTransactions: boolean) => {
    const result = await request.run(async (signal) => {
      await client.removeCategoryOverride(transaction.provider, transaction.id, applyToMatchingTransactions, signal);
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
