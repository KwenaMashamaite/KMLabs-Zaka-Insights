import { useMemo } from 'react';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { AuthSession } from '../../auth/models/AuthSession';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import { createHomeFinancialRequests } from './homeFinancialRequests';

export function useHomeViewModel(session: AuthSession) {
  const requests = useMemo(() => createHomeFinancialRequests(
    new TransactionsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
  ), [session.accessToken]);

  const balance = useLoadBoundary('home-balance', requests.balance);
  const cashFlow = useLoadBoundary('home-cash-flow', requests.cashFlow);
  const recent = useLoadBoundary('home-recent', requests.recent);
  const refresh = () => {
    void balance.refresh();
    void cashFlow.refresh();
    void recent.refresh();
  };
  const activity = [balance.activity, cashFlow.activity, recent.activity].includes('refresh')
    ? 'refresh' : 'idle';
  const refreshControl = useLoadRefreshControl(activity, refresh);

  return {
    displayName: session.profile.name || 'there',
    balance, cashFlow, recent, refreshControl,
  };
}

export type HomeViewModel = ReturnType<typeof useHomeViewModel>;
