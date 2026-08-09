import { useEffect, useState } from 'react';
import { TransactionOverrideHistoryEntry, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface OverrideHistoryViewModel {
  entries: TransactionOverrideHistoryEntry[];
  isLoading: boolean;
  error: string | null;
}

export function useOverrideHistoryViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): OverrideHistoryViewModel {
  const [entries, setEntries] = useState<TransactionOverrideHistoryEntry[]>([]);
  const request = useTransactionRequestState();

  useEffect(() => {
    void request.run(async (signal) => {
      const result = await client.getOverrideHistory(transaction.provider, transaction.id, signal);
      setEntries(result);
      return result;
    });
  }, [client, request.run, transaction.id, transaction.provider]);

  return { entries, isLoading: request.isLoading, error: request.error };
}
