import type { TransactionAccount, TransactionFilter, TransactionRecord } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { buildProviderTransactionQueries, deriveSummaries, formatMonth, monthEnd, monthKey, monthStart, uniqueProviders } from './transactionFormatting';

import type { BankCategoryIcon } from '../models/BankCategoryIcon';
import type { CustomTransactionCategory } from '../models/CustomTransactionCategory';
import type { TransactionCategoryRuleOptions } from '../models/TransactionCategoryRuleOptions';

export const allCategoryPeriod = 'all';
export const formatCategoryPeriod = (month: string) => month === allCategoryPeriod ? 'All time' : formatMonth(month);
import type { TransactionCategoryMatch } from '../models/TransactionCategoryMatch';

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
  matches?: TransactionCategoryMatch[],
): Promise<TransactionRecord[]> {
  const filter: TransactionFilter = {
    accountNumbers: null, category, description: null, flow: null,
    fromDate: month === allCategoryPeriod ? null : monthStart(month), toDate: month === allCategoryPeriod ? null : monthEnd(month),
    sort: { sortBy: category === null ? 1 : 8, direction: 2 },
  };
  const queries = matches?.length ? matches.flatMap((match) =>
    buildProviderTransactionQueries(accounts, [match.provider], { ...filter, category: match.category }))
    : buildProviderTransactionQueries(accounts, uniqueProviders(accounts), filter);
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

export async function loadCategoryBreakdown(client: CategoryClient, category: string, month: string, signal: AbortSignal, matches?: TransactionCategoryMatch[]) {
  const accounts = await client.getAccounts(signal);
  return loadCategoryRecords(client, accounts, month, category, signal, matches);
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
  detail?: string;
  cardLabel?: string;
  provider?: string;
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
    const key = cardLabel ? JSON.stringify([name, row.provider, row.accountNumber, cardReference]) : JSON.stringify([name, row.provider]);
    const item = groups.get(key) ?? { key, name, cardLabel, provider: row.provider, amount: 0 };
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

type TransactionCategoryPeriodClient = CategoryClient & Pick<ITransactionsApiClient, 'getCustomCategories' | 'getCategoryOptions' | 'getBankCategoryIcons'>;

export async function loadTransactionCategoryPeriod(client: TransactionCategoryPeriodClient, selected: string | undefined,
  previous: string | undefined, signal: AbortSignal) {
  const [accounts, custom, options, bankIcons] = await Promise.all([
    client.getAccounts(signal), client.getCustomCategories(signal), client.getCategoryOptions(signal),
    client.getBankCategoryIcons(signal).catch((failure: unknown) => {
      if (signal.aborted) throw failure;
      return undefined;
    }),
  ]);
  if (!Array.isArray(accounts) || !Array.isArray(custom) || !Array.isArray(options)) {
    throw new Error('The category response is incomplete.');
  }
  const months = categoryStatementMonths(accounts);
  const valid = (value: string | undefined): value is string => value === allCategoryPeriod || Boolean(value && months.includes(value));
  const month = valid(selected) ? selected : valid(previous) ? previous : months[0] ?? allCategoryPeriod;
  return { month, months, custom, options, bankIcons, transactions: await loadCategoryRecords(client, accounts, month, null, signal) };
}

export interface TransactionCategoryListItem {
  name: string;
  transactionCount: number;
  amount: number;
  providers: string[];
  custom?: CustomTransactionCategory;
  bankIcon?: string | null;
  matches: TransactionCategoryMatch[];
}

const categoryKey = (name: string) => name.trim().toLowerCase();

export function transactionCategoryLists(transactions: readonly TransactionRecord[], custom: readonly CustomTransactionCategory[],
  options: readonly TransactionCategoryRuleOptions[], period: string, bankIcons?: readonly BankCategoryIcon[]) {
  const bankIconsByName = new Map((bankIcons ?? []).map((entry) => [categoryKey(entry.category), entry.icon]));
  const customByName = new Map(custom.map((category) => [categoryKey(category.name), category]));
  const bank = new Map<string, TransactionCategoryListItem>();
  const own = new Map<string, TransactionCategoryListItem>();
  const ensure = (name: string, category?: CustomTransactionCategory) => {
    const key = categoryKey(name);
    const map = category ? own : bank;
    const item = map.get(key) ?? { name: category?.name ?? name, transactionCount: 0, amount: 0, providers: [], matches: [], custom: category, bankIcon: category || !bankIcons ? undefined : bankIconsByName.get(key) ?? null };
    map.set(key, item);
    return item;
  };
  const addProvider = (item: TransactionCategoryListItem, provider: string) => {
    if (provider && !item.providers.includes(provider)) item.providers.push(provider);
  };
  const addMatch = (item: TransactionCategoryListItem, provider: string, category: string) => {
    if (provider && !item.matches.some((match) => match.provider === provider && match.category === category)) item.matches.push({ provider, category });
  };
  // All time includes unused definitions. Period lists contain actual matches only.
  if (period === allCategoryPeriod) {
    for (const category of custom) ensure(category.name, category);
    for (const option of options) {
      for (const name of option.transactionTypes) {
        const key = categoryKey(name);
        if (!key || key === 'no category' || customByName.has(key)) continue;
        const item = ensure(name.trim());
        addMatch(item, option.provider, name.trim());
      }
    }
  }
  for (const row of transactions) {
    const name = (row.categoryOverride || row.category || '').trim();
    if (!name) continue;
    const item = ensure(name, customByName.get(categoryKey(name)));
    item.transactionCount++;
    item.amount += absoluteRowAmount(row);
    addProvider(item, row.provider);
    addMatch(item, row.provider, name);
  }
  const sort = (map: Map<string, TransactionCategoryListItem>) => [...map.values()].sort((a, b) =>
    Number(b.transactionCount > 0) - Number(a.transactionCount > 0) || b.amount - a.amount || a.name.localeCompare(b.name, 'en-ZA'));
  return { bank: sort(bank), custom: sort(own) };
}
