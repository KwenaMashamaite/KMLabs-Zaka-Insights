import type { TransactionRecord } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';

export function saveTransactionDescription(
  client: Pick<ITransactionsApiClient, 'updateDescriptionOverride'>,
  transaction: TransactionRecord,
  description: string,
  applyToMatchingTransactions: boolean,
  signal: AbortSignal,
): Promise<TransactionRecord> {
  const trimmed = description.trim();
  if (!trimmed) {
    return Promise.reject(new Error('Description is required.'));
  }

  return client.updateDescriptionOverride(transaction.provider, transaction.id, {
    description: trimmed,
    applyToMatchingTransactions,
  }, signal);
}

export function revertTransactionDescription(
  client: Pick<ITransactionsApiClient, 'removeDescriptionOverride'>,
  transaction: TransactionRecord,
  applyToMatchingTransactions: boolean,
  signal: AbortSignal,
): Promise<TransactionRecord> {
  return client.removeDescriptionOverride(transaction.provider, transaction.id, applyToMatchingTransactions, signal);
}
