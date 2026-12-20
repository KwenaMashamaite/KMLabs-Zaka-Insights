import type { TransactionCategoryRuleOptions, TransactionRecord } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';

const categoryKey = (value: string) => value.trim().toLowerCase();

export function providerCategoryOptions(provider: string, ruleOptions: readonly TransactionCategoryRuleOptions[], includeUncategorised = false): string[] {
  const options = new Map<string, string>();
  for (const rule of ruleOptions) {
    if (categoryKey(rule.provider) !== categoryKey(provider)) {
      continue;
    }

    for (const category of rule.transactionTypes) {
      const key = categoryKey(category);
      if (key && (includeUncategorised || key !== 'no category') && !options.has(key)) {
        options.set(key, category.trim());
      }
    }
  }
  return [...options.values()].sort((left, right) => left.localeCompare(right));
}

export function selectedProviderCategory(category: string, options: readonly string[]): string | undefined {
  return options.find((option) => categoryKey(option) === categoryKey(category));
}

export function hasTransactionCategoryChanges(
  currentCategory: string,
  selectedCategory: string | undefined,
  applyToMatching: boolean,
  applyToFuture: boolean,
): boolean {
  return Boolean(selectedCategory &&
    (categoryKey(selectedCategory) !== categoryKey(currentCategory) || applyToMatching || applyToFuture));
}

export function filterProviderCategories(options: readonly string[], search: string): string[] {
  return options.filter((option) => categoryKey(option).includes(categoryKey(search)));
}

export function saveTransactionCategory(
  client: Pick<ITransactionsApiClient, 'updateCategoryOverride'>,
  transaction: TransactionRecord,
  category: string,
  options: readonly string[],
  applyToMatchingTransactions: boolean,
  applyToFutureTransactions: boolean,
  signal: AbortSignal,
): Promise<TransactionRecord> {
  const selected = selectedProviderCategory(category, options);
  if (!selected) {
    return Promise.reject(new Error('Choose a category available for this provider.'));
  }

  return client.updateCategoryOverride(transaction.provider, transaction.id, {
    category: selected,
    applyToMatchingTransactions,
    applyToFutureTransactions,
  }, signal);
}

export function revertTransactionCategory(
  client: Pick<ITransactionsApiClient, 'removeCategoryOverride'>,
  transaction: TransactionRecord,
  applyToMatchingTransactions: boolean,
  signal: AbortSignal,
): Promise<TransactionRecord> {
  return client.removeCategoryOverride(transaction.provider, transaction.id, applyToMatchingTransactions, signal);
}
