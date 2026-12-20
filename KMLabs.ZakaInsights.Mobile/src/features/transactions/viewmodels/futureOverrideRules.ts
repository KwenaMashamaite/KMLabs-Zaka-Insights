import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation.ts';
import type { TransactionOverrideRule } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';

export type FutureOverrideIdentity = Pick<TransactionOverrideRule, 'provider' | 'id'>;
export interface FutureOverrideSort {
  field: 'date' | 'bank' | 'description' | 'category';
  direction: 'asc' | 'desc';
}

export const defaultFutureOverrideSort: FutureOverrideSort = { field: 'date', direction: 'desc' };

export function futureOverrideKey(rule: FutureOverrideIdentity): string {
  return JSON.stringify([rule.provider.toLowerCase(), rule.id]);
}

export function removeCancelledOverride(rules: TransactionOverrideRule[], cancelled: FutureOverrideIdentity): TransactionOverrideRule[] {
  const key = futureOverrideKey(cancelled);
  return rules.filter((rule) => futureOverrideKey(rule) !== key);
}

export async function loadFutureOverrides(
  client: Pick<ITransactionsApiClient, 'getOverrideRules'>,
  signal: AbortSignal,
): Promise<TransactionOverrideRule[]> {
  const rules = await client.getOverrideRules(signal);
  if (!Array.isArray(rules) || rules.some((rule) => !rule
    || !Number.isFinite(rule.id) || typeof rule.provider !== 'string' || typeof rule.description !== 'string'
    || typeof rule.category !== 'string' || typeof rule.overrideCategory !== 'string' || typeof rule.createdAtUtc !== 'string')) {
    throw new Error('The future override response is incomplete.');
  }
  return rules;
}

export function cancelFutureOverride(
  client: Pick<ITransactionsApiClient, 'removeOverrideRule'>,
  rule: FutureOverrideIdentity,
  signal: AbortSignal,
): Promise<void> {
  return client.removeOverrideRule(rule.provider, rule.id, signal);
}

export function displayedFutureOverrides(rules: readonly TransactionOverrideRule[], search: string, sort: FutureOverrideSort) {
  const words = search.trim().toLowerCase().split(/\s+/).filter(Boolean);
  const filtered = rules.filter((rule) => {
    const text = [rule.description, rule.provider, bankProviderPresentation(rule.provider).label, rule.category, rule.overrideCategory].join(' ').toLowerCase();
    return words.every((word) => text.includes(word));
  });
  const direction = sort.direction === 'asc' ? 1 : -1;
  const compareText = (left: string, right: string) => left.localeCompare(right, 'en-ZA', { sensitivity: 'base' });
  return filtered.sort((left, right) => {
    if (sort.field === 'date') {
      const first = Date.parse(left.createdAtUtc);
      const second = Date.parse(right.createdAtUtc);
      if (!Number.isFinite(first) || !Number.isFinite(second)) {
        return Number.isFinite(first) ? -1 : Number.isFinite(second) ? 1 : 0;
      }
      return direction * (first - second);
    }
    if (sort.field === 'bank') {
      return direction * compareText(bankProviderPresentation(left.provider).label, bankProviderPresentation(right.provider).label);
    }
    if (sort.field === 'description') {
      return direction * compareText(left.description, right.description);
    }
    return direction * (compareText(left.category, right.category) || compareText(left.overrideCategory, right.overrideCategory));
  });
}

export function futureOverrideSortLabel(sort: FutureOverrideSort): string {
  if (sort.field === 'date') return sort.direction === 'desc' ? 'Newest first' : 'Oldest first';
  const label = { bank: 'Bank', description: 'Description', category: 'Category' }[sort.field];
  return label + (sort.direction === 'asc' ? ' (A to Z)' : ' (Z to A)');
}

const dateFormat = new Intl.DateTimeFormat('en-ZA', { day: '2-digit', month: 'short', year: 'numeric' });

export function futureOverrideDate(value: string): string {
  const time = Date.parse(value);
  return Number.isFinite(time) ? dateFormat.format(time) : 'Date unavailable';
}
