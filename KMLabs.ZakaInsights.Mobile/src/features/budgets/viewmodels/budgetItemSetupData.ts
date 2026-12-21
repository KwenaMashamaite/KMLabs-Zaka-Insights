import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import type { GroupingCategoryRule } from '../../transactions/models/GroupingCategoryRule';
import type { TransactionCategory } from '../../transactions/models/TransactionCategory';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { BudgetItem } from '../models/BudgetItem';
import type { BudgetRule } from '../models/BudgetRule';
import { descriptionMatchTypes } from '../models/DescriptionMatchType';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';

export async function loadBudgetCategoryGroup(client: Pick<ITransactionsApiClient, 'getCategories' | 'getGroupingCategoryRules'>,
  id: number, signal: AbortSignal) {
  const [groups, rules] = await Promise.all([client.getCategories(signal), client.getGroupingCategoryRules(id, signal)]);
  return { group: groups.find((group) => group.id === id), groups, rules };
}

export interface BudgetItemSetupData {
  group?: TransactionCategory;
  inheritedRules: GroupingCategoryRule[];
  itemIcons: Map<number, string>;
}

export async function loadBudgetItemSetup(budgets: Pick<IBudgetsApiClient, 'getBudgetItems'>,
  transactions: Pick<ITransactionsApiClient, 'getCategories' | 'getGroupingCategoryRules'>,
  budgetId: number, month: string, groupId: number | null | undefined, includeIcons: boolean, signal: AbortSignal): Promise<BudgetItemSetupData> {
  const [category, items] = await Promise.all([
    groupId ? loadBudgetCategoryGroup(transactions, groupId, signal) : undefined,
    includeIcons ? budgets.getBudgetItems(budgetId, month, signal) : [],
  ]);
  return { group: category?.group, inheritedRules: category?.group ? category.rules : [],
    itemIcons: new Map(items.map(({ id, icon }) => [id, icon])) };
}

export function budgetSetupRelationships(item: Pick<BudgetItem, 'components'>) {
  return {
    included: item.components.filter(({ isExcluded }) => !isExcluded),
    excluded: item.components.filter(({ isExcluded }) => isExcluded),
  };
}

export function budgetSetupRuleCopy(rule: BudgetRule) {
  const category = rule.category?.trim();
  const text = rule.descriptionValue?.trim();
  const title = rule.name?.trim() || category || text || 'Matching rule';
  const provider = rule.provider?.trim() ? bankProviderPresentation(rule.provider).label : 'Any provider';
  const condition = descriptionMatchTypes.find(({ value }) => value === rule.descriptionMatchType)?.label.toLowerCase();
  return {
    title,
    subtitle: category && category.toLowerCase() !== title.toLowerCase() ? provider + ' · ' + category : provider,
    description: text ? (condition ? 'Description ' + condition + ' “' + text + '”' : 'Description: “' + text + '”') : undefined,
  };
}
