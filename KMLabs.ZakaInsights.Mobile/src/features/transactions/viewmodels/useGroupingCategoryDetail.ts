import { useCallback } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { monthEnd, monthStart } from './transactionFormatting';

export function useGroupingCategoryDetail(client: ITransactionsApiClient, id: number, month: string) {
  const load = useCallback(async (signal: AbortSignal) => {
    const [categories, rules, result] = await Promise.all([
      client.getCategories(signal), client.getGroupingCategoryRules(id, signal), client.queryGroupingCategory(id, {
        fromDate: month === 'all' ? null : monthStart(month), toDate: month === 'all' ? null : monthEnd(month), sort: { sortBy: 1, direction: 2 },
      }, signal),
    ]);
    const category = categories.find((item) => item.id === id);
    if (!category || !Array.isArray(rules) || !Array.isArray(result.transactions) || !Array.isArray(result.summaries)) {
      throw new Error('The grouping category response is incomplete.');
    }
    return { category, categories, rules, transactions: result.transactions, summaries: result.summaries };
  }, [client, id, month]);
  return useLoadBoundary(JSON.stringify([id, month]), load);
}
