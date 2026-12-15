import { useCallback, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { defaultFutureOverrideSort, displayedFutureOverrides, FutureOverrideSort, loadFutureOverrides } from './futureOverrideRules';

export function useFutureOverridesViewModel(client: ITransactionsApiClient) {
  const [search, setSearch] = useState('');
  const [sort, setSort] = useState<FutureOverrideSort>(defaultFutureOverrideSort);
  const load = useCallback((signal: AbortSignal) => loadFutureOverrides(client, signal), [client]);
  const state = useLoadBoundary('future-category-overrides', load);
  const rules = useMemo(() => displayedFutureOverrides(state.data ?? [], search, sort), [search, sort, state.data]);
  return { state, rules, search, sort, setSearch, setSort };
}
