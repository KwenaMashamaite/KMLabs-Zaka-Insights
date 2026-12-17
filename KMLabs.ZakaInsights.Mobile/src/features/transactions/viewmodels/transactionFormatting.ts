import type {
  ProviderTransactionQuery,
  TransactionAccount,
  TransactionFilter,
  TransactionFilterState,
  TransactionRecord,
  TransactionSort,
  TransactionSummary,
} from '../models/TransactionApiTypes';

export const defaultTransactionSort: TransactionSort = { sortBy: 1, direction: 2 };

export function createTransactionFilter(month = monthKey(new Date())): TransactionFilterState {
  return {
    providers: [],
    accountNumbers: [],
    month,
    category: '',
    description: '',
    minimumAmount: '',
    maximumAmount: '',
    sort: defaultTransactionSort,
  };
}

export function monthKey(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`;
}

export function monthStart(month: string): string {
  return `${month}-01T00:00:00.000Z`;
}

export function monthEnd(month: string): string {
  const [year, monthNumber] = month.split('-').map(Number);
  return new Date(Date.UTC(year, monthNumber, 0, 23, 59, 59, 999)).toISOString();
}

export function dateRangeFilter(filter: TransactionFilterState): TransactionFilter {
  return {
    accountNumbers: filter.accountNumbers.length > 0 ? filter.accountNumbers : null,
    category: filter.category.trim() || null,
    description: filter.description.trim() || null,
    flow: filter.flow === 'MoneyIn' ? 1 : filter.flow === 'MoneyOut' ? 2 : null,
    fromDate: filter.fromDate ? filter.fromDate + 'T00:00:00.000Z' : monthStart(filter.month),
    toDate: filter.toDate ? filter.toDate + 'T23:59:59.999Z' : monthEnd(filter.month),
    minimumAmount: parseOptionalNumber(filter.minimumAmount),
    maximumAmount: parseOptionalNumber(filter.maximumAmount),
    ...(filter.minimumMoneyIn?.trim() ? { minimumMoneyIn: parseOptionalNumber(filter.minimumMoneyIn) } : {}),
    ...(filter.maximumMoneyIn?.trim() ? { maximumMoneyIn: parseOptionalNumber(filter.maximumMoneyIn) } : {}),
    ...(filter.minimumMoneyOut?.trim() ? { minimumMoneyOut: parseOptionalNumber(filter.minimumMoneyOut) } : {}),
    ...(filter.maximumMoneyOut?.trim() ? { maximumMoneyOut: parseOptionalNumber(filter.maximumMoneyOut) } : {}),
    ...(filter.minimumFee?.trim() ? { minimumFee: parseOptionalNumber(filter.minimumFee) } : {}),
    ...(filter.maximumFee?.trim() ? { maximumFee: parseOptionalNumber(filter.maximumFee) } : {}),
    ...(filter.minimumBalance?.trim() ? { minimumBalance: parseOptionalNumber(filter.minimumBalance) } : {}),
    ...(filter.maximumBalance?.trim() ? { maximumBalance: parseOptionalNumber(filter.maximumBalance) } : {}),
    sort: filter.sort,
  };
}
export function parseOptionalNumber(value: string): number | null {
  const parsed = Number(value.replace(',', '.').trim());
  if (!value.trim() || !Number.isFinite(parsed)) {
    return null;
  }

  return parsed;
}

export function amountFor(transaction: TransactionRecord): number {
  return transaction.moneyIn ?? transaction.moneyOut ?? transaction.fee ?? 0;
}

export function absoluteAmountFor(transaction: TransactionRecord): number {
  return Math.abs(amountFor(transaction));
}

export function formatMoney(amount: number | null | undefined): string {
  if (amount == null || !Number.isFinite(amount)) {
    return '—';
  }

  return new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR', maximumFractionDigits: 2 }).format(amount);
}

export function formatCompactMoney(amount: number): string {
  return new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR', notation: 'compact', maximumFractionDigits: 1 }).format(amount);
}

export function formatDate(value: string): string {
  return new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', year: 'numeric' }).format(new Date(value));
}

export function formatShortDate(value: string): string {
  return new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short' }).format(new Date(value));
}

export function formatMonth(month: string): string {
  const [year, monthNumber] = month.split('-').map(Number);
  return new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric' }).format(new Date(Date.UTC(year, monthNumber - 1, 1)));
}

export function formatMonthRange(month: string): string {
  const [year, monthNumber] = month.split('-').map(Number);
  const start = new Date(Date.UTC(year, monthNumber - 1, 1));
  const end = new Date(Date.UTC(year, monthNumber, 0));
  return `${new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short' }).format(start)} – ${new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', year: 'numeric' }).format(end)}`;
}

export function deriveSummaries(transactions: TransactionRecord[]): TransactionSummary[] {
  const moneyIn = transactions.reduce((total, transaction) => total + (transaction.moneyIn ?? 0), 0);
  const moneyOut = transactions.reduce((total, transaction) => total + (transaction.moneyOut ?? 0), 0);
  const fees = transactions.reduce((total, transaction) => total + (transaction.fee ?? 0), 0);

  return [
    { name: 'IN', total: moneyIn, items: [] },
    { name: 'OUT', total: moneyOut, items: [] },
    { name: 'FEES', total: fees, items: [] },
  ];
}

export function uniqueProviders(accounts: Array<{ provider: string }>): string[] {
  return Array.from(new Set(accounts.map((account) => account.provider).filter(Boolean)));
}

export function buildProviderTransactionQueries(accounts: TransactionAccount[], providers: string[], filter: TransactionFilter, selections?: TransactionFilterState['accountSelections']): ProviderTransactionQuery[] {
  const queries: Array<ProviderTransactionQuery | null> = providers.map((provider) => {
    const providerAccountNumbers = accounts
      .filter((account) => account.provider === provider && (!selections?.length || selections.some((selection) => selection.provider === provider && selection.accountNumber === account.accountNumber)))
      .map((account) => account.accountNumber)
      .filter((accountNumber) => !filter.accountNumbers?.length || filter.accountNumbers.includes(accountNumber));

    if (providerAccountNumbers.length === 0) {
      return null;
    }

    return { provider, filter: { ...filter, accountNumbers: providerAccountNumbers } };
  });

  return queries.filter((query): query is ProviderTransactionQuery => query !== null);
}

export function latestStatementMonth(accounts: Array<{ statementMonths: string[] }>): string | undefined {
  const months = accounts.flatMap((account) => account.statementMonths ?? []).filter(Boolean);
  return months.sort((left, right) => new Date(right).getTime() - new Date(left).getTime())[0]?.slice(0, 7);
}

export function groupByDate(transactions: TransactionRecord[]): Array<{ date: string; items: TransactionRecord[] }> {
  const groups = new Map<string, TransactionRecord[]>();
  transactions.forEach((transaction) => {
    const date = transaction.date.slice(0, 10);
    groups.set(date, [...(groups.get(date) ?? []), transaction]);
  });

  return Array.from(groups.entries())
    .sort(([left], [right]) => right.localeCompare(left))
    .map(([date, items]) => ({ date, items }));
}

export function dateLabel(date: string): string {
  return new Intl.DateTimeFormat('en-ZA', { weekday: 'short', day: '2-digit', month: 'short' }).format(new Date(`${date}T12:00:00`));
}

export function formatTransactionPeriod(filter: TransactionFilterState, compact = false): string {
  if (filter.fromDate && filter.toDate) {
    const formatter = new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' });
    return formatter.format(new Date(filter.fromDate + 'T12:00:00Z')) + ' – ' + formatter.format(new Date(filter.toDate + 'T12:00:00Z'));
  }
  return compact ? formatMonth(filter.month) : formatMonthRange(filter.month);
}

/** Fetch options from the draft's date and account scope, independently of the chosen category. */
export function transactionCategoryQueries(accounts: TransactionAccount[], filter: TransactionFilterState): ProviderTransactionQuery[] {
  const providers = filter.providers.length ? filter.providers : uniqueProviders(accounts);
  const scope = {
    ...createTransactionFilter(filter.month),
    fromDate: filter.fromDate,
    toDate: filter.toDate,
    accountNumbers: filter.accountNumbers,
  };
  return buildProviderTransactionQueries(accounts, providers, dateRangeFilter(scope), filter.accountSelections);
}

export function transactionCategoryOptions(transactions: TransactionRecord[], summaries: TransactionSummary[]): string[] {
  const options = new Map<string, string>();
  const names = [...summaries.flatMap(({ items }) => items.map(({ name }) => name)), ...transactions.map(({ category }) => category)];
  for (const value of names) {
    const name = value?.trim();
    if (name && !options.has(name.toLowerCase())) options.set(name.toLowerCase(), name);
  }
  return Array.from(options.values()).sort((a, b) => a.localeCompare(b, 'en-ZA'));
}

export function searchTransactionCategories(categories: string[], search: string): string[] {
  const query = search.trim().toLowerCase();
  return categories.filter((category) => category.toLowerCase().includes(query));
}