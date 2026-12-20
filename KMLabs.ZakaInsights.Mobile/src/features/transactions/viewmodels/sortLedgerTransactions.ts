import type { TransactionRecord, TransactionSort } from '../models/TransactionApiTypes';
import { ledgerAmount } from './transactionLedgerPresentation.ts';

export function sortLedgerTransactions(transactions: TransactionRecord[], sort: TransactionSort): TransactionRecord[] {
  const direction = sort.direction === 1 ? 1 : -1;
  const value = (transaction: TransactionRecord): string | number | null => {
    switch (sort.sortBy) {
      case 1: return transaction.date;
      case 2: return transaction.nameOverride || transaction.descriptionOverride || transaction.description;
      case 3: return transaction.categoryOverride || transaction.category;
      case 4: return transaction.moneyIn ?? 0;
      case 5: return transaction.moneyOut ?? 0;
      case 6: return transaction.fee ?? 0;
      case 7: return transaction.balance ?? null;
      case 8: return ledgerAmount(transaction).amount;
      case 9: {
        const direction = ledgerAmount(transaction).direction;
        return direction === 'in' ? 1 : direction === 'out' ? 2 : null;
      }
    }
  };

  // The multi-provider response contains individually sorted provider results.
  return [...transactions].sort((left, right) => {
    const a = value(left);
    const b = value(right);
    if (a === null || b === null) {
      return a === b ? 0 : a === null ? 1 : -1;
    }
    const comparison = typeof a === 'string' && typeof b === 'string'
      ? a.localeCompare(b, 'en-ZA', { sensitivity: 'base' })
      : Number(a) - Number(b);
    return comparison ? comparison * direction : right.date.localeCompare(left.date);
  });
}