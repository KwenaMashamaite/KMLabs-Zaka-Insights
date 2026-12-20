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
export const transactionSortFields = [
  { value: 1, label: 'Date' }, { value: 2, label: 'Description' }, { value: 8, label: 'Amount' },
  { value: 3, label: 'Category' }, { value: 4, label: 'Money in' }, { value: 5, label: 'Money out' },
  { value: 6, label: 'Fees' }, { value: 7, label: 'Balance' }, { value: 9, label: 'Money flow' },
] as const;

export function transactionSortDirections(field: TransactionSort['sortBy']): Array<{ value: '1' | '2'; label: string }> {
  switch (field) {
    case 1: return [{ value: '2', label: 'Newest first' }, { value: '1', label: 'Oldest first' }];
    case 2:
    case 3: return [{ value: '1', label: 'A to Z' }, { value: '2', label: 'Z to A' }];
    case 9: return [{ value: '1', label: 'Money in first' }, { value: '2', label: 'Money out first' }];
    default: return [{ value: '2', label: 'Highest first' }, { value: '1', label: 'Lowest first' }];
  }
}

export function defaultTransactionSortDirection(field: TransactionSort['sortBy']): TransactionSort['direction'] {
  return field === 2 || field === 3 ? 1 : 2;
}

export function ledgerSortLabel(sort: TransactionSort): string {
  if (sort.sortBy === 1 || sort.sortBy === 9) {
    return transactionSortDirections(sort.sortBy).find((option) => option.value === String(sort.direction))!.label;
  }
  const field = transactionSortFields.find((item) => item.value === sort.sortBy)!.label;
  if (sort.sortBy === 2 || sort.sortBy === 3) return field + (sort.direction === 1 ? ' A–Z' : ' Z–A');
  return field + (sort.direction === 1 ? ' ↑' : ' ↓');
}

export function ledgerSortAccessibilityLabel(sort: TransactionSort): string {
  const field = transactionSortFields.find((item) => item.value === sort.sortBy)!.label;
  const direction = transactionSortDirections(sort.sortBy).find((option) => option.value === String(sort.direction))!.label.toLowerCase();
  return 'Sort transactions, ' + field + ', ' + direction;
}

export function ledgerCompactDateLabel(date: string): string {
  return new Intl.DateTimeFormat('en-ZA', {
    day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
  }).format(new Date(date.slice(0, 10) + 'T12:00:00Z'));
}
