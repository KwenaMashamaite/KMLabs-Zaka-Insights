import { useCallback, useMemo } from 'react';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { defaultFutureOverrideSort, displayedFutureOverrides, FutureOverrideSort, loadFutureOverrides } from './futureOverrideRules';

export function useFutureOverridesViewModel(client: ITransactionsApiClient) {
  const [search, setSearch] = useWorkspacePosition('importRuleSearch', '');
  const [sort, setSort] = useWorkspacePosition<FutureOverrideSort>('importRuleSort', defaultFutureOverrideSort);
  const load = useCallback((signal: AbortSignal) => loadFutureOverrides(client, signal), [client]);
  const state = useLoadBoundary('future-category-overrides', load);
  const rules = useMemo(() => displayedFutureOverrides(state.data ?? [], search, sort), [search, sort, state.data]);
  return { state, rules, search, sort, setSearch, setSort };
}
