import { useCallback, useEffect, useState } from 'react';
import { TransactionAccount, TransactionFilterState } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { createTransactionFilter } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface TransactionFiltersViewModel {
  filter: TransactionFilterState;
  accounts: TransactionAccount[];
  providers: string[];
  isLoading: boolean;
  error: string | null;
  setFilter: (filter: TransactionFilterState) => void;
  clear: () => void;
  apply: () => TransactionFilterState;
}

export function useTransactionFiltersViewModel(client: ITransactionsApiClient, initialFilter: TransactionFilterState): TransactionFiltersViewModel {
  const [filter, setFilter] = useState(initialFilter);
  const [accounts, setAccounts] = useState<TransactionAccount[]>([]);
  const request = useTransactionRequestState();

  useEffect(() => {
    void request.run(async (signal) => {
      const result = await client.getAccounts(signal);
      setAccounts(result);
      return result;
    });
  }, [client, request.run]);

  const clear = useCallback(() => setFilter(createTransactionFilter(initialFilter.month)), [initialFilter.month]);

  return {
    filter,
    accounts,
    providers: Array.from(new Set(accounts.map((account) => account.provider))),
    isLoading: request.isLoading,
    error: request.error,
    setFilter,
    clear,
    apply: () => filter,
  };
}
