import type { TransactionAccount, TransactionFilterState, TransactionRecord, TransactionSummary } from '../models/TransactionApiTypes';
import { normalizeTransactionSort } from './transactionFilterDraft';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, dateRangeFilter, latestStatementMonth, uniqueProviders } from './transactionFormatting';
export interface LedgerData {
  accounts: TransactionAccount[];
  filter: TransactionFilterState;
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
}

export async function loadTransactionLedger(
  client: Pick<ITransactionsApiClient, 'getAccounts' | 'queryTransactions'>,
  initialFilter: TransactionFilterState | undefined,
  defaults: TransactionFilterState,
  signal: AbortSignal,
  previous: LedgerData | undefined,
): Promise<LedgerData> {
  const accounts = await client.getAccounts(signal);
  const filter = normalizeTransactionSort(initialFilter ?? previous?.filter ?? {
    ...defaults,
    month: latestStatementMonth(accounts) ?? defaults.month,
  }, accounts);
  const providers = filter.providers.length ? filter.providers : uniqueProviders(accounts);
  const queries = buildProviderTransactionQueries(accounts, providers, dateRangeFilter(filter), filter.accountSelections);
  if (queries.length === 0) {
    return { accounts, filter, transactions: [], summaries: [] };
  }

  const result = await client.queryTransactions(queries, signal);
  if (!Array.isArray(result.transactions) || !Array.isArray(result.summaries)) {
    throw new Error('The transaction response is incomplete.');
  }

  return { accounts, filter, transactions: result.transactions, summaries: result.summaries };
}
