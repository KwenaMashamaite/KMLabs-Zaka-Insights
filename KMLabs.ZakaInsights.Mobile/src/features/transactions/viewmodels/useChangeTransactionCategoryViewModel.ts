import { useCallback, useEffect, useMemo, useState } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface ChangeTransactionCategoryViewModel {
  categoryOptions: string[];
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
  const [categoryOptions, setCategoryOptions] = useState<string[]>([]);
  const currentCategory = transaction.categoryOverride || transaction.category;
  const [category, setCategory] = useState(currentCategory);
  const [applyToMatching, setApplyToMatching] = useState(false);
  const [applyToFuture, setApplyToFuture] = useState(false);
  const [validationError, setValidationError] = useState<string | null>(null);
  const request = useTransactionRequestState();

  useEffect(() => {
    void request.run(async (signal) => {
      const options = await client.getCategoryRuleOptions(signal);
      const providerOptions = options
        .filter((option) => option.provider.toLowerCase() === transaction.provider.toLowerCase())
        .flatMap((option) => option.transactionTypes)
        .filter((value) => value.trim() && value.toLowerCase() !== 'no category');
      setCategoryOptions(Array.from(new Set([currentCategory, ...providerOptions])).sort((left, right) => left.localeCompare(right)));
      return options;
    });
  }, [client, currentCategory, request.run, transaction.provider]);

  const save = useCallback(async () => {
    if (!category.trim()) {
      setValidationError('Category is required.');
      return false;
    }

    setValidationError(null);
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

  return useMemo(() => ({ categoryOptions, category, applyToMatching, applyToFuture, isLoading: request.isLoading, error: validationError ?? request.error, setCategory: (value: string) => { setValidationError(null); setCategory(value); }, setApplyToMatching, setApplyToFuture, save }), [applyToFuture, applyToMatching, category, categoryOptions, request.error, request.isLoading, save, validationError]);
}
