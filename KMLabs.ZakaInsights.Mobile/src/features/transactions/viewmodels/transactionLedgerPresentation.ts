import type { AppColors } from '../../../theme/appTheme';
import type { TransactionRecord, TransactionSort, TransactionSummary } from '../models/TransactionApiTypes';

export function ledgerRowKey(transaction: TransactionRecord): string {
  return JSON.stringify([transaction.provider, transaction.id]);
}

export function searchLedger(transactions: TransactionRecord[], search: string, retainedKey?: string): TransactionRecord[] {
  const query = search.trim().toLowerCase();
  if (!query) {
    return transactions;
  }

  return transactions.filter((transaction) =>
    ledgerRowKey(transaction) === retainedKey || [transaction.description, transaction.originalDescription, transaction.nameOverride, transaction.descriptionOverride]
      .some((value) => value?.toLowerCase().includes(query)));
}

export function groupLedgerByDate(transactions: TransactionRecord[]): Array<{ date: string; data: TransactionRecord[] }> {
  const groups = new Map<string, TransactionRecord[]>();
  for (const transaction of transactions) {
    const date = transaction.date.slice(0, 10);
    const group = groups.get(date);
    if (group) {
      group.push(transaction);
    } else {
      groups.set(date, [transaction]);
    }
  }

  // Preserve the API order of the groups and of the rows within each group.
  return Array.from(groups, ([date, data]) => ({ date, data }));
}

export function ledgerAmount(transaction: TransactionRecord): { amount: number | null; direction: 'in' | 'out' | 'unknown' } {
  if (transaction.moneyIn != null && transaction.moneyIn !== 0) {
    return { amount: Math.abs(transaction.moneyIn), direction: 'in' };
  }
  if (transaction.moneyOut != null && transaction.moneyOut !== 0) {
    return { amount: Math.abs(transaction.moneyOut), direction: 'out' };
  }
  if (transaction.fee != null && transaction.fee !== 0) {
    return { amount: Math.abs(transaction.fee), direction: 'out' };
  }
  if (transaction.moneyIn === 0 || transaction.moneyOut === 0 || transaction.fee === 0) {
    return { amount: 0, direction: 'unknown' };
  }
  return { amount: null, direction: 'unknown' };
}

export function transactionAmountColor(
  direction: 'in' | 'out' | 'unknown',
  colors: Pick<AppColors, 'positive' | 'error' | 'text'>,
): string {
  return direction === 'in' ? colors.positive : direction === 'out' ? colors.error : colors.text;
}

export function ledgerSummary(summaries: TransactionSummary[], name: 'in' | 'out' | 'fees'): TransactionSummary | undefined {
  const names = { in: ['money in', 'in'], out: ['money out', 'out'], fees: ['fees', 'fee'] };
  return summaries.find((summary) => names[name].includes(summary.name.trim().toLowerCase()));
}

export function ledgerAccountSuffix(accountNumber: string): string {
  return accountNumber ? '•••• ' + accountNumber.slice(-4) : '';
}

export function ledgerDateLabel(date: string): string {
  return new Intl.DateTimeFormat('en-ZA', {
    weekday: 'short', day: '2-digit', month: 'long', year: 'numeric', timeZone: 'UTC',
  }).format(new Date(date + 'T12:00:00Z'));
}
export function ledgerSortLabel(sort: TransactionSort): string {
  const labels = {
    1: 'Date', 2: 'Description', 3: 'Category', 4: 'Money in', 5: 'Money out',
    6: 'Fees', 7: 'Balance', 8: 'Amount', 9: 'Flow',
  };
  return labels[sort.sortBy] + (sort.direction === 1 ? ' ↑' : ' ↓');
}
