import type { TransactionAccount, TransactionFilter, TransactionRecord } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, deriveSummaries, monthEnd, monthKey, monthStart, uniqueProviders } from './transactionFormatting';

type CategoryClient = Pick<ITransactionsApiClient, 'getAccounts' | 'queryTransactions'>;

export function categoryStatementMonths(accounts: readonly Pick<TransactionAccount, 'statementMonths'>[]): string[] {
  const months = accounts.flatMap((account) => (account.statementMonths ?? []).map((month) => month.slice(0, 7)));
  return [...new Set(months.filter((month) => /^[0-9]{4}-(0[1-9]|1[0-2])$/.test(month)))].sort().reverse();
}

async function loadCategoryRecords(
  client: CategoryClient,
  accounts: TransactionAccount[],
  month: string,
  category: string | null,
  signal: AbortSignal,
): Promise<TransactionRecord[]> {
  const filter: TransactionFilter = {
    accountNumbers: null, category, description: null, flow: null,
    fromDate: monthStart(month), toDate: monthEnd(month),
    sort: { sortBy: category === null ? 1 : 8, direction: 2 },
  };
  const queries = buildProviderTransactionQueries(accounts, uniqueProviders(accounts), filter);
  if (!queries.length) {
    return [];
  }

  const data = await client.queryTransactions(queries, signal);
  if (!Array.isArray(data.transactions)) {
    throw new Error('The transaction response is incomplete.');
  }
  return data.transactions;
}

export async function loadDerivedCategoryPeriod(
  client: CategoryClient,
  selectedMonth: string | undefined,
  previousMonth: string | undefined,
  signal: AbortSignal,
) {
  const accounts = await client.getAccounts(signal);
  const months = categoryStatementMonths(accounts);
  const selected = selectedMonth && months.includes(selectedMonth) ? selectedMonth : undefined;
  const previous = previousMonth && (!months.length || months.includes(previousMonth)) ? previousMonth : undefined;
  const month = selected ?? previous ?? months[0] ?? monthKey(new Date());
  return { month, months, transactions: await loadCategoryRecords(client, accounts, month, null, signal) };
}

export async function loadCategoryBreakdown(client: CategoryClient, category: string, month: string, signal: AbortSignal) {
  const accounts = await client.getAccounts(signal);
  return loadCategoryRecords(client, accounts, month, category, signal);
}

const absoluteRowAmount = (row: TransactionRecord) => Math.abs(row.moneyIn ?? row.moneyOut ?? row.fee ?? 0);

export function summarizeDerivedCategories(transactions: readonly TransactionRecord[]) {
  const byCategory = new Map<string, { name: string; transactionCount: number; amount: number }>();
  for (const row of transactions) {
    const name = row.categoryOverride || row.category;
    if (!name) {
      continue;
    }
    const item = byCategory.get(name) ?? { name, transactionCount: 0, amount: 0 };
    item.transactionCount += 1;
    item.amount += absoluteRowAmount(row);
    byCategory.set(name, item);
  }
  return [...byCategory.values()].sort((left, right) => right.amount - left.amount || left.name.localeCompare(right.name));
}

export interface CategorySpendingItem {
  key: string;
  name: string;
  cardLabel?: string;
  amount: number;
  percentage: number;
}

export function summarizeCategoryBreakdown(transactions: TransactionRecord[]) {
  const groups = new Map<string, Omit<CategorySpendingItem, 'percentage'>>();
  let total = 0;
  for (const row of transactions) {
    const amount = Math.abs(row.moneyOut ?? 0);
    if (!Number.isFinite(amount) || amount === 0) continue;

    const name = row.nameOverride?.trim() || row.descriptionOverride?.trim() || row.description?.trim() || 'Unnamed transaction';
    const cardReference = row.cardReference?.trim().replace(/[^0-9]/g, '').slice(-4);
    const cardLabel = cardReference?.length === 4 ? 'Card ' + cardReference : undefined;
    // Scope reported card suffixes by account to avoid combining cards from different accounts.
    const key = cardLabel ? JSON.stringify([name, row.provider, row.accountNumber, cardReference]) : JSON.stringify([name]);
    const item = groups.get(key) ?? { key, name, cardLabel, amount: 0 };
    item.amount += amount;
    groups.set(key, item);
    total += amount;
  }
  return {
    summaries: deriveSummaries(transactions),
    total,
    items: [...groups.values()].map((item) => ({ ...item, percentage: item.amount / total }))
      .sort((left, right) => right.amount - left.amount || left.name.localeCompare(right.name) || left.key.localeCompare(right.key)),
  };
}
