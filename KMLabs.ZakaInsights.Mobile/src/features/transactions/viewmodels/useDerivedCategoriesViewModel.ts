import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { loadTransactionCategoryPeriod, transactionCategoryLists } from './derivedCategoryData';

type CategoryPeriod = Awaited<ReturnType<typeof loadTransactionCategoryPeriod>>;

export function useDerivedCategoriesViewModel(client: ITransactionsApiClient, initialMonth?: string) {
  const [selectedMonth, selectMonth] = useWorkspacePosition<string | undefined>('categoryMonth', initialMonth);
  const [knownMonths, setKnownMonths] = useState<string[]>([]);
  const load = useCallback(async (signal: AbortSignal, previous: CategoryPeriod | undefined) => {
    const result = await loadTransactionCategoryPeriod(client, selectedMonth, previous?.month, signal);
    if (!signal.aborted) setKnownMonths(result.months);
    return result;
  }, [client, selectedMonth]);
  const state = useLoadBoundary(selectedMonth ?? 'default', load);
  const month = state.data?.month ?? selectedMonth;
  const items = useMemo(() => transactionCategoryLists(state.data?.transactions ?? [],
    state.data?.custom ?? [], state.data?.options ?? [], month ?? '', state.data?.bankIcons), [state.data, month]);
  return { state, items, month, months: state.data?.months ?? knownMonths, selectMonth };
}
