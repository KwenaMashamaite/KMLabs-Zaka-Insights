import { useCallback } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { loadOverrideHistory, overrideHistoryKey } from './transactionOverrideHistory';

export function useOverrideHistoryViewModel(client: ITransactionsApiClient, { provider, id }: TransactionRecord) {
  const load = useCallback((signal: AbortSignal) => loadOverrideHistory(client, provider, id, signal), [client, id, provider]);
  return useLoadBoundary(overrideHistoryKey(provider, id), load);
}
