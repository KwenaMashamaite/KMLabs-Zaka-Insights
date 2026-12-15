import type { TransactionRecord } from '../models/TransactionApiTypes';
import { ledgerRowKey } from './transactionLedgerPresentation';

export function replaceTransaction(transactions: TransactionRecord[], updated: TransactionRecord): TransactionRecord[] {
  const key = ledgerRowKey(updated);
  return transactions.map((transaction) => ledgerRowKey(transaction) === key ? { ...transaction, ...updated } : transaction);
}
