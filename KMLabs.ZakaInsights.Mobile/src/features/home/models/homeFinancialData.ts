import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { TransactionSummary } from '../../transactions/models/TransactionSummary';

const accountKinds = [
  { id: 'transactional', label: 'Transactional accounts' },
  { id: 'credit', label: 'Credit accounts' },
  { id: 'savings', label: 'Savings accounts' },
] as const;

type HomeAccountKind = typeof accountKinds[number]['id'];

export interface HomeAccountBalance {
  key: string;
  provider: string;
  accountNumber: string;
  accountType: string;
  kind: HomeAccountKind | null;
  name: string;
  amount: number | null;
  date: string | null;
}

interface HomeProviderBalance {
  provider: string;
  total: number | null;
  accountCount: number;
  reportedCount: number;
}

export interface HomeBalanceGroup {
  kind: HomeAccountKind;
  label: string;
  total: number | null;
  providers: HomeProviderBalance[];
}

export interface HomeBalance {
  accounts: HomeAccountBalance[];
  groups: HomeBalanceGroup[];
  missingCount: number;
  unclassifiedCount: number;
  mixedDates: boolean;
}

export interface HomePeriod {
  month: string;
  fromDate: string;
  toDate: string;
  latestStatementDate: string | null;
  accountCount: number;
  coveredCount: number;
  completeCount: number;
}

export interface HomeCashFlow {
  period: HomePeriod | null;
  moneyIn: number | null;
  moneyOut: number | null;
  net: number | null;
  partial: boolean;
}

export interface HomeActivityItem {
  provider: string;
  key: string;
  description: string;
  date: string;
  amount: number | null;
  isTransfer: boolean;
}

function datePart(value: string | null | undefined): string | null {
  const match = value?.match(/^(\d{4}-\d{2}-\d{2})(?:T|$)/);
  if (!match) {
    return null;
  }

  const date = new Date(match[1] + 'T00:00:00Z');
  return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === match[1]
    ? match[1] : null;
}

function finite(value: number | null | undefined): number | null {
  return value != null && Number.isFinite(value) ? value : null;
}

function accountKind(value: TransactionAccount['kind']): HomeAccountKind | null {
  const normalized = String(value).trim().toLowerCase();
  return accountKinds.find(({ id }, index) => normalized === id || normalized === String(index + 1))?.id ?? null;
}

function cents(value: number | null): number | null {
  if (value === null) return null;
  const minorUnits = Math.round(Math.abs(value) * 100);
  return Number.isSafeInteger(minorUnits) ? (value < 0 ? -minorUnits : minorUnits) : null;
}

function balanceTotal(accounts: HomeAccountBalance[]): number | null {
  const amounts = accounts.flatMap((account) => {
    const minorUnits = cents(account.amount);
    return minorUnits === null ? [] : [BigInt(minorUnits)];
  });
  if (!amounts.length) return null;
  const total = amounts.reduce((sum, minorUnits) => sum + minorUnits, 0n);
  return total >= BigInt(Number.MIN_SAFE_INTEGER) && total <= BigInt(Number.MAX_SAFE_INTEGER)
    ? Number(total) / 100 : null;
}

function identity(value: string): string {
  return value.trim().toLowerCase();
}

function groupsFor(accounts: HomeAccountBalance[]): HomeBalanceGroup[] {
  return accountKinds.flatMap(({ id, label }) => {
    const rows = accounts.filter((account) => account.kind === id);
    if (!rows.length) return [];
    const providers = new Map<string, HomeAccountBalance[]>();
    for (const account of rows) {
      const key = identity(account.provider);
      const group = providers.get(key) ?? [];
      group.push(account);
      providers.set(key, group);
    }
    return [{
      kind: id, label, total: balanceTotal(rows),
      providers: Array.from(providers.values(), (items) => ({
        provider: items[0].provider,
        total: balanceTotal(items),
        accountCount: items.length,
        reportedCount: items.filter(({ amount }) => amount !== null).length,
      })),
    }];
  });
}

function compareAccounts(left: HomeAccountBalance, right: HomeAccountBalance): number {
  const order = (kind: HomeAccountKind | null) => kind === null
    ? accountKinds.length : accountKinds.findIndex(({ id }) => id === kind);
  return order(left.kind) - order(right.kind)
    || identity(left.provider).localeCompare(identity(right.provider))
    || left.name.localeCompare(right.name)
    || left.key.localeCompare(right.key);
}

export function homeBalance(accounts: TransactionAccount[]): HomeBalance {
  const byAccount = new Map<string, HomeAccountBalance>();
  for (const account of accounts) {
    const key = JSON.stringify([identity(account.provider), identity(account.accountNumber)]);
    const date = datePart(account.statementToDate);
    const amount = date === null ? null : cents(finite(account.currentBalance));
    const item = {
      key, provider: account.provider, accountNumber: account.accountNumber,
      accountType: account.accountType, kind: accountKind(account.kind), name: account.name,
      amount: amount === null ? null : amount / 100, date,
    };
    const previous = byAccount.get(key);
    if (!previous || (item.amount !== null && previous.amount === null) ||
      ((item.amount === null) === (previous.amount === null) && (item.date ?? '') > (previous.date ?? ''))) {
      byAccount.set(key, item);
    }
  }
  const distinct = [...byAccount.values()].sort(compareAccounts);
  const classified = distinct.filter(({ kind }) => kind !== null);
  return {
    accounts: distinct,
    groups: groupsFor(classified),
    missingCount: distinct.filter(({ amount }) => amount === null).length,
    unclassifiedCount: distinct.length - classified.length,
    mixedDates: new Set(classified.flatMap(({ amount, date }) => amount === null ? [] : [date])).size > 1,
  };
}

export function homeBalanceIndex(accounts: HomeAccountBalance[], selectedKey: string | null): number {
  return Math.max(0, accounts.findIndex(({ key }) => key === selectedKey));
}

export function homeBalancePage(offset: number, pageWidth: number, count: number): number {
  if (pageWidth <= 0 || count <= 0 || !Number.isFinite(offset)) return 0;
  return Math.max(0, Math.min(count - 1, Math.round(offset / pageWidth)));
}

export function homePeriod(accounts: TransactionAccount[]): HomePeriod | null {
  const dates = accounts.flatMap((account) => {
    const end = datePart(account.statementToDate);
    const months = (account.statementMonths ?? []).map((month) => datePart(month) ?? datePart(month + '-01'));
    return [...months, end].filter((date): date is string => date !== null);
  }).sort();
  const latest = dates.at(-1);
  if (!latest) {
    return null;
  }

  const month = latest.slice(0, 7);
  const [year, monthNumber] = month.split('-').map(Number);
  const monthEnd = new Date(Date.UTC(year, monthNumber, 0)).toISOString().slice(0, 10);
  const ends = accounts.map((account) => datePart(account.statementToDate))
    .filter((date): date is string => date !== null && date.slice(0, 7) === month).sort();
  const end = ends.at(-1) ?? monthEnd;
  return {
    month,
    fromDate: month + '-01T00:00:00.000Z',
    toDate: end + 'T23:59:59.999Z',
    latestStatementDate: ends.at(-1) ?? null,
    accountCount: accounts.length,
    coveredCount: accounts.filter((account) => {
      const from = datePart(account.statementFromDate);
      const to = datePart(account.statementToDate);
      return (to !== null && to.slice(0, 7) === month) ||
        (from !== null && to !== null && from <= monthEnd && to >= month + '-01') ||
        (account.statementMonths ?? []).some((value) =>
          (datePart(value) ?? datePart(value + '-01'))?.slice(0, 7) === month);
    }).length,
    completeCount: accounts.filter((account) => {
      const from = datePart(account.statementFromDate);
      const to = datePart(account.statementToDate);
      return from !== null && to !== null && from <= month + '-01' && to >= end;
    }).length,
  };
}

export function homeCashFlow(period: HomePeriod, summaries: TransactionSummary[], transactions: TransactionRecord[]): HomeCashFlow {
  const reportable = transactions.filter((item) => !item.isSplitParent && !item.isMatchedInternalTransfer);
  const hasAmount = (item: TransactionRecord) =>
    finite(item.moneyIn) !== null || finite(item.moneyOut) !== null || finite(item.fee) !== null;
  const missing = reportable.filter((item) => !hasAmount(item)).length;
  const unavailable = missing > 0 && missing === reportable.length;
  const total = (name: string) => unavailable ? null :
    finite(summaries.find((item) => item.name.toLowerCase() === name)?.total);
  return {
    period,
    moneyIn: total('money in'),
    moneyOut: total('money out'),
    net: total('net movement'),
    partial: missing > 0 || period.completeCount < period.accountCount,
  };
}

export function homeRecent(transactions: TransactionRecord[]): HomeActivityItem[] {
  return transactions
    .filter((transaction) => !transaction.isSplitParent && datePart(transaction.date) !== null)
    .sort((left, right) => right.date.localeCompare(left.date) ||
      left.provider.localeCompare(right.provider) || right.id - left.id)
    .slice(0, 3)
    .map((transaction) => {
      const incoming = finite(transaction.moneyIn);
      const outgoing = finite(transaction.moneyOut);
      const fee = finite(transaction.fee);
      const hasIn = incoming !== null && incoming !== 0;
      const hasOut = outgoing !== null && outgoing !== 0;
      const amount = hasIn && hasOut ? null
        : hasIn ? Math.abs(incoming!)
        : hasOut ? -Math.abs(outgoing!)
        : fee !== null && fee !== 0 ? -Math.abs(fee)
        : incoming !== null || outgoing !== null || fee !== null ? 0 : null;
      return {
        key: transaction.provider + ':' + transaction.id,
        provider: transaction.provider,
        description: transaction.nameOverride || transaction.descriptionOverride || transaction.description || 'Transaction',
        date: datePart(transaction.date)!,
        amount,
        isTransfer: transaction.isMatchedInternalTransfer,
      };
    });
}
