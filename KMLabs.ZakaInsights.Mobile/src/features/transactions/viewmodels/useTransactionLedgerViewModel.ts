import { useCallback, useMemo, useState } from 'react';
import { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { TransactionAccount, TransactionFilterState, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { LedgerData, loadTransactionLedger } from './loadTransactionLedger';
import { createTransactionFilter } from './transactionFormatting';
import { searchLedger } from './transactionLedgerPresentation';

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
  const load = useCallback(
    (signal: AbortSignal, previous: LedgerData | undefined) => loadTransactionLedger(client, route.filter, route.defaults, signal, previous),
    [client, route],
  );
  const { refresh, ...state } = useLoadBoundary(filterKey, load);
  const transactions = state.data?.transactions ?? [];
  const visibleTransactions = useMemo(() => searchLedger(transactions, search), [transactions, search]);

  return {
    state,
    accounts: state.data?.accounts ?? [],
    filter: state.data?.filter ?? route.filter ?? route.defaults,
    transactions,
    summaries: state.data?.summaries ?? [],
    search,
    visibleTransactions,
    setSearch,
    refresh,
  };
}