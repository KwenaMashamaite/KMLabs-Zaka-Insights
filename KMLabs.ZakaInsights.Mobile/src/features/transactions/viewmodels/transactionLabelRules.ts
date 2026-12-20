import type { CustomTransactionCategory } from '../models/CustomTransactionCategory';
import type { TransactionCategoryRuleOptions } from '../models/TransactionCategoryRuleOptions';

const key = (value: string) => value.trim().toLowerCase();

export function suppliedTransactionLabels(options: TransactionCategoryRuleOptions[], custom: CustomTransactionCategory[]) {
  const customs = new Set(custom.map((label) => key(label.name)));
  const labels = new Map<string, { name: string; providers: Set<string> }>();
  for (const { transactionTypes, provider } of options) {
    for (const name of transactionTypes) {
      const identifier = key(name);
      if (!identifier || customs.has(identifier)) continue;
      const existing = labels.get(identifier) ?? { name: name.trim(), providers: new Set<string>() };
      existing.providers.add(provider);
      labels.set(identifier, existing);
    }
  }
  return [...labels.values()].sort((a, b) => a.name.localeCompare(b.name));
}

export function validateTransactionLabel(name: string, custom: CustomTransactionCategory[], supplied: string[], ignoreId?: number) {
  const normalized = key(name);
  if (!normalized) return 'Enter a category name.';
  if (name.trim().length > 150) return 'Use 150 characters or fewer.';
  if (custom.some((label) => label.id !== ignoreId && key(label.name) === normalized) || supplied.some((label) => key(label) === normalized)) {
    return 'A transaction category with that name already exists.';
  }
}

export function transactionLabelFailure(error: unknown, operation: 'save' | 'delete') {
  const message = error instanceof Error ? error.message.toLowerCase() : '';
  if (message.includes('already exists')) return 'A transaction category with that name already exists.';
  if (operation === 'delete' && (message.includes('in use') || message.includes('used') || message.includes('assigned'))) {
    return 'This category is in use and can’t be deleted.';
  }
  return operation === 'delete' ? 'Couldn’t delete the category. Try again.' : 'Couldn’t save the category. Try again.';
}
