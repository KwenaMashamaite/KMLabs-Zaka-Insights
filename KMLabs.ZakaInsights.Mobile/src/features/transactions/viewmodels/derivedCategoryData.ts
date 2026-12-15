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
  const month = selectedMonth ?? previousMonth ?? months[0] ?? monthKey(new Date());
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

export function summarizeCategoryBreakdown(transactions: TransactionRecord[]) {
  const groups = new Map<string, number>();
  let total = 0;
  for (const row of transactions) {
    const name = row.nameOverride || row.descriptionOverride || row.description || 'Unnamed transaction';
    const amount = absoluteRowAmount(row);
    total += amount;
    groups.set(name, (groups.get(name) ?? 0) + amount);
  }
  return {
    summaries: deriveSummaries(transactions),
    total,
    items: [...groups].map(([name, amount]) => ({ name, amount, percentage: total > 0 ? amount / total : 0 }))
      .sort((left, right) => right.amount - left.amount || left.name.localeCompare(right.name)),
  };
}
