import { useCallback } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { ISavingsApiClient } from '../services/ISavingsApiClient';

export function useSavingsAccounts(client: ISavingsApiClient) {
  const load = useCallback((signal: AbortSignal) => client.getAccounts(signal), [client]);
  return useLoadBoundary('savings-accounts', load);
}
