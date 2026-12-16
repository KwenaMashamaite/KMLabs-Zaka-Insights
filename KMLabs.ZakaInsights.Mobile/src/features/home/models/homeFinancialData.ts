import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { TransactionSummary } from '../../transactions/models/TransactionSummary';

export interface HomeBalanceGroup {
  date: string;
  accountCount: number;
  total: number;
}

export interface HomeBalance {
  accountCount: number;
  hasAccounts: boolean;
  reportedCount: number;
  total: number | null;
  latestStatementDate: string | null;
  earlierBalances: HomeBalanceGroup[];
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

function isCashAccount(account: TransactionAccount): boolean {
  return account.kind === 1 || account.kind === 3 ||
    (typeof account.kind === 'string' && ['transactional', 'savings', '1', '3'].includes(account.kind.toLowerCase()));
}

export function homeBalance(accounts: TransactionAccount[]): HomeBalance {
  const cashAccounts = accounts.filter(isCashAccount);
  const reported = cashAccounts.filter((account) =>
    finite(account.currentBalance) !== null && datePart(account.statementToDate) !== null);
  const byDate = new Map<string, HomeBalanceGroup>();
  reported.forEach((account) => {
    const date = datePart(account.statementToDate)!;
    const group = byDate.get(date) ?? { date, accountCount: 0, total: 0 };
    group.accountCount += 1;
    group.total += account.currentBalance!;
    byDate.set(date, group);
  });
  const groups = Array.from(byDate.values()).sort((left, right) => right.date.localeCompare(left.date));
  const latest = groups[0];
  return {
    accountCount: cashAccounts.length,
    hasAccounts: accounts.length > 0,
    reportedCount: latest?.accountCount ?? 0,
    total: latest?.total ?? null,
    latestStatementDate: latest?.date ?? null,
    earlierBalances: groups.slice(1),
  };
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
