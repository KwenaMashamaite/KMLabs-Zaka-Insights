import { useCallback, useMemo, useState } from 'react';
import { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { TransactionAccount, TransactionFilterState, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { buildProviderTransactionQueries, createTransactionFilter, dateRangeFilter, deriveSummaries, latestStatementMonth, uniqueProviders } from './transactionFormatting';

interface LedgerData {
  accounts: TransactionAccount[];
  filter: TransactionFilterState;
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
}

export interface TransactionLedgerViewModel {
  state: LoadSnapshot<LedgerData>;
  filter: TransactionFilterState;
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
  accounts: TransactionAccount[];
  search: string;
  visibleTransactions: TransactionRecord[];
  setSearch: (value: string) => void;
  refresh: () => Promise<void>;
}

export function useTransactionLedgerViewModel(client: ITransactionsApiClient, initialFilter?: TransactionFilterState): TransactionLedgerViewModel {
  const [search, setSearch] = useState('');
  const filterKey = JSON.stringify(initialFilter ?? null);
  const route = useMemo(() => ({ filter: initialFilter, defaults: createTransactionFilter() }), [filterKey]);

  const load = useCallback(async (signal: AbortSignal, previous: LedgerData | undefined): Promise<LedgerData> => {
    const accounts = await client.getAccounts(signal);
    const filter = route.filter ?? previous?.filter ?? {
      ...route.defaults,
      month: latestStatementMonth(accounts) ?? route.defaults.month,
    };
    const providers = filter.providers.length ? filter.providers : uniqueProviders(accounts);
    const queries = buildProviderTransactionQueries(accounts, providers, dateRangeFilter(filter));
    if (queries.length === 0) {
      return { accounts, filter, transactions: [], summaries: deriveSummaries([]) };
    }

    const result = await client.queryTransactions(queries, signal);
    const transactions = result.transactions ?? [];
    const summaries = result.summaries?.length ? result.summaries : deriveSummaries(transactions);

    return { accounts, filter, transactions, summaries };
  }, [client, route]);

  const { refresh, ...state } = useLoadBoundary(filterKey, load);
  const transactions = state.data?.transactions ?? [];
  const normalizedSearch = search.trim().toLowerCase();

  return {
    state,
    accounts: state.data?.accounts ?? [],
    filter: state.data?.filter ?? route.filter ?? route.defaults,
    transactions,
    summaries: state.data?.summaries ?? [],
    search,
    visibleTransactions: transactions.filter((transaction) =>
      `${transaction.description} ${transaction.nameOverride ?? ''}`.toLowerCase().includes(normalizedSearch)),
    setSearch,
    refresh,
  };
}
