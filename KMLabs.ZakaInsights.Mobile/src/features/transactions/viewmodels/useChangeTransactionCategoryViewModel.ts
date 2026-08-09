import { useCallback, useEffect, useState } from 'react';
import { TransactionCategory, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface ChangeTransactionCategoryViewModel {
  categories: TransactionCategory[];
  category: string;
  applyToMatching: boolean;
  applyToFuture: boolean;
  isLoading: boolean;
  error: string | null;
  setCategory: (category: string) => void;
  setApplyToMatching: (value: boolean) => void;
  setApplyToFuture: (value: boolean) => void;
  save: () => Promise<boolean>;
}

export function useChangeTransactionCategoryViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): ChangeTransactionCategoryViewModel {
  const [categories, setCategories] = useState<TransactionCategory[]>([]);
  const [category, setCategory] = useState(transaction.categoryOverride || transaction.category);
  const [applyToMatching, setApplyToMatching] = useState(false);
  const [applyToFuture, setApplyToFuture] = useState(false);
  const request = useTransactionRequestState();

  useEffect(() => {
    void request.run(async (signal) => {
      const loaded = await client.getCategories(signal);
      setCategories(loaded);
      return loaded;
    });
  }, [client, request.run]);

  const save = useCallback(async () => {
    if (!category.trim()) {
      return false;
    }

    const result = await request.run(async (signal) => {
      await client.updateCategoryOverride(transaction.provider, transaction.id, {
        category: category.trim(),
        applyToMatchingTransactions: applyToMatching,
        applyToFutureTransactions: applyToFuture,
      }, signal);
      return true;
    });
    return result === true;
  }, [applyToFuture, applyToMatching, category, client, request.run, transaction.id, transaction.provider]);

  return { categories, category, applyToMatching, applyToFuture, isLoading: request.isLoading, error: request.error, setCategory, setApplyToMatching, setApplyToFuture, save };
}
