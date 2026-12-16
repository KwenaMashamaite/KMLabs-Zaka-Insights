import type { TransactionRecord } from '../models/TransactionRecord';
import type { TransactionSplit } from '../models/TransactionSplit';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';

export class TransactionSplitLoadError extends Error {}

function belongsToAccount(record: TransactionRecord, target: TransactionRecord): boolean {
  return record.provider.toLowerCase() === target.provider.toLowerCase()
    && record.accountNumber === target.accountNumber;
}

export async function loadTransactionSplit(
  client: Pick<ITransactionsApiClient, 'getSplit'>,
  selected: TransactionRecord,
  signal: AbortSignal,
): Promise<TransactionSplit> {
  const records = await client.getSplit(selected.provider, selected.id, signal);
  const parentId = selected.parentTransactionId ?? selected.id;
  const scoped = records.filter((record) => belongsToAccount(record, selected));
  const parent = scoped.find((record) => record.id === parentId && record.parentTransactionId == null);
  if (!parent) {
    throw new TransactionSplitLoadError('The imported parent transaction could not be found.');
  }

  const lines = scoped.filter((record) => record.parentTransactionId === parent.id).sort((a, b) => a.id - b.id);
  if ((parent.isSplitParent && lines.length < 2)
    || (selected.parentTransactionId != null && !lines.some((line) => line.id === selected.id))) {
    throw new TransactionSplitLoadError('The saved split lines could not be loaded.');
  }
  return { parent, lines };
}

export function loadSplitEditorData(
  client: Pick<ITransactionsApiClient, 'getSplit' | 'getCategoryOptions'>,
  selected: TransactionRecord,
  signal: AbortSignal,
  initial: boolean,
  snapshot?: TransactionSplit,
) {
  const selectedIsUnsplit = !selected.isSplitParent && selected.parentTransactionId == null;
  const loadedSplit = initial && snapshot && belongsToAccount(snapshot.parent, selected)
    && (snapshot.parent.id === selected.id || snapshot.lines.some((line) => line.id === selected.id));
  const split: TransactionSplit | Promise<TransactionSplit> = loadedSplit && snapshot
    ? snapshot
    : initial && selectedIsUnsplit
      ? { parent: selected, lines: [] }
      : loadTransactionSplit(client, selected, signal);
  return Promise.all([split, client.getCategoryOptions(signal, selected.provider)]);
}
