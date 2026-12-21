import type { BudgetTransaction } from '../models/BudgetTransaction';

export function budgetTransactionLedgerRecord(row: BudgetTransaction) {
  const record = row.ledgerTransaction;
  return record && Number.isSafeInteger(record.id) && record.id > 0 && typeof record.provider === 'string' && record.provider.trim()
    ? record
    : undefined;
}
