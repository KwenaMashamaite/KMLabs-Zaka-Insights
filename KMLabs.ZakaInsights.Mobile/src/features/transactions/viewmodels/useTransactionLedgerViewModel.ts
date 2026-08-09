import { useCallback, useEffect, useMemo, useState } from 'react';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { TransactionAccount, TransactionFilterState, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { buildProviderTransactionQueries, createTransactionFilter, dateRangeFilter, deriveSummaries, latestStatementMonth, uniqueProviders } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface TransactionLedgerViewModel {
  accounts: TransactionAccount[];
  filter: TransactionFilterState;
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
  isLoading: boolean;
  error: string | null;
  search: string;
  visibleTransactions: TransactionRecord[];
  setSearch: (value: string) => void;
  refresh: () => void;
}

export function useTransactionLedgerViewModel(client: ITransactionsApiClient, initialFilter?: TransactionFilterState): TransactionLedgerViewModel {
  const [accounts, setAccounts] = useState<TransactionAccount[]>([]);
  const [filter, setFilter] = useState<TransactionFilterState>(() => initialFilter ?? createTransactionFilter());
  const [transactions, setTransactions] = useState<TransactionRecord[]>([]);
  const [summaries, setSummaries] = useState<TransactionSummary[]>([]);
  const [search, setSearch] = useState('');
  const request = useTransactionRequestState();
  const initialFilterKey = useMemo(() => JSON.stringify(initialFilter ?? null), [initialFilter]);

  const load = useCallback(async (requestedFilter: TransactionFilterState) => {
    const result = await request.run(async (signal) => {
      const loadedAccounts = await client.getAccounts(signal);
      const effectiveFilter = initialFilter ? requestedFilter : { ...requestedFilter, month: latestStatementMonth(loadedAccounts) ?? requestedFilter.month };
      setAccounts(loadedAccounts);
      setFilter(effectiveFilter);
      const providers = effectiveFilter.providers.length ? effectiveFilter.providers : uniqueProviders(loadedAccounts);
      return client.queryTransactions(buildProviderTransactionQueries(loadedAccounts, providers, dateRangeFilter(effectiveFilter)), signal);
    });

    if (result) {
      setTransactions(result.transactions ?? []);
      setSummaries(result.summaries?.length ? result.summaries : deriveSummaries(result.transactions ?? []));
    }
  }, [client, initialFilter, request.run]);

  useEffect(() => {
    const requestedFilter = initialFilter ?? createTransactionFilter();
    void load(requestedFilter);
  }, [initialFilterKey, load]);

  return {
    accounts,
    filter,
    transactions,
    summaries,
    isLoading: request.isLoading,
    error: request.error,
    search,
    visibleTransactions: transactions.filter((transaction) => `${transaction.description} ${transaction.nameOverride ?? ''}`.toLowerCase().includes(search.trim().toLowerCase())),
    setSearch,
    refresh: () => void load(filter),
  };
}
