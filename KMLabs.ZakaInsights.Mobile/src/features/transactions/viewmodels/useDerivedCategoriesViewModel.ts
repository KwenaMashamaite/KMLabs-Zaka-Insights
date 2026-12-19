import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { loadDerivedCategoryPeriod, summarizeDerivedCategories } from './derivedCategoryData';

type CategoryPeriod = Awaited<ReturnType<typeof loadDerivedCategoryPeriod>>;

export function useDerivedCategoriesViewModel(client: ITransactionsApiClient, initialMonth?: string) {
  const [selectedMonth, selectMonth] = useWorkspacePosition<string | undefined>('categoryMonth', initialMonth);
  const [knownMonths, setKnownMonths] = useState<string[]>([]);
  const load = useCallback(async (signal: AbortSignal, previous: CategoryPeriod | undefined) => {
    const result = await loadDerivedCategoryPeriod(client, selectedMonth, previous?.month, signal);
    if (!signal.aborted) {
      setKnownMonths(result.months);
    }
    return result;
  }, [client, selectedMonth]);
  const state = useLoadBoundary(selectedMonth ?? 'default', load);
  const items = useMemo(() => summarizeDerivedCategories(state.data?.transactions ?? []), [state.data]);
  return { state, items, month: state.data?.month ?? selectedMonth, months: state.data?.months ?? knownMonths, selectMonth };
}
