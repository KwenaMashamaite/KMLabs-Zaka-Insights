import type { GroupingCategoryRuleInput } from '../models/GroupingCategoryRule';
import type { SaveGroupingCategoryRequest } from '../models/SaveGroupingCategoryRequest';
import type { TransactionCategoryRuleOptions } from '../models/TransactionCategoryRuleOptions';
import type { TransactionCategory } from '../models/TransactionApiTypes';

export function groupingDraft(category?: TransactionCategory, parentCategoryId?: number): SaveGroupingCategoryRequest {
  return {
    name: category?.name ?? '', icon: category?.icon || 'category',
    parentCategoryId: category?.parentCategoryId ?? parentCategoryId ?? null,
    componentCategoryIds: (category?.components ?? []).filter((item) => !item.isExcluded).map((item) => item.categoryId),
    excludedComponentCategoryIds: (category?.components ?? []).filter((item) => item.isExcluded).map((item) => item.categoryId),
    rules: (category?.rules ?? []).map(({ provider, category, descriptionValue, descriptionMatchType, name }) =>
      ({ provider, category, descriptionValue, descriptionMatchType, name })),
  };
}

export const blankGroupingRule: GroupingCategoryRuleInput = {
  provider: '', category: null, descriptionValue: null, descriptionMatchType: null, name: null,
};
export const groupingMatchNames = { 1: 'Equals', 2: 'Contains', 3: 'Does not contain' } as const;

function key(value?: string | null) { return value?.trim().toLowerCase() || ''; }

export function ruleSummary(rule: GroupingCategoryRuleInput): string {
  return [rule.provider, rule.category, rule.descriptionValue
    ? 'Description ' + (rule.descriptionMatchType ? groupingMatchNames[rule.descriptionMatchType].toLowerCase() : '') + ' ' + rule.descriptionValue : null].filter(Boolean).join(' · ');
}

export function validateGroupingRule(rule: GroupingCategoryRuleInput): string | undefined {
  if (!key(rule.provider)) return 'Choose a provider.';
  if (!key(rule.category) && !key(rule.descriptionValue)) return 'Choose a category, choose a transaction description, or both.';
  if (key(rule.descriptionValue) && ![1, 2, 3].includes(rule.descriptionMatchType ?? 0)) return 'Choose how to match the description.';
  if ((rule.category?.trim().length ?? 0) > 40) return 'The provider category cannot exceed 40 characters.';
  if ((rule.descriptionValue?.trim().length ?? 0) > 240) return 'The description condition cannot exceed 240 characters.';
  if ((rule.name?.trim().length ?? 0) > 120) return 'The rule name cannot exceed 120 characters.';
  return undefined;
}

export function groupingDescriptionOptions(options: readonly TransactionCategoryRuleOptions[], rule: GroupingCategoryRuleInput): string[] {
  const provider = options.find((option) => key(option.provider) === key(rule.provider));
  // Never substitute provider-wide descriptions when a category is selected.
  const descriptions = key(rule.category)
    ? provider?.descriptionsByTransactionType?.find((item) => key(item.category) === key(rule.category))?.descriptions
    : provider?.descriptions;
  const available = new Set((descriptions ?? []).map((value) => value.trim()).filter((value) => value.length > 0 && value.length <= 240));
  if (rule.descriptionValue) available.add(rule.descriptionValue);
  return [...available];
}

export function changeGroupingRuleScope(rule: GroupingCategoryRuleInput, scope: Partial<Pick<GroupingCategoryRuleInput, 'provider' | 'category'>>) {
  const next = { ...rule, ...scope };
  if (key(next.provider) !== key(rule.provider)) {
    return { ...next, category: null, descriptionValue: null, descriptionMatchType: null };
  }
  return key(next.category) === key(rule.category) ? next : { ...next, descriptionValue: null, descriptionMatchType: null };
}

export function eligibleGroupingParents(categories: readonly TransactionCategory[], editingId?: number) {
  if (editingId === undefined) return [...categories];
  const indexed = new Map(categories.map((category) => [category.id, category]));
  return categories.filter((category) => {
    const visited = new Set<number>();
    let cursor: number | null | undefined = category.id;
    while (cursor != null && !visited.has(cursor)) {
      if (cursor === editingId) return false;
      visited.add(cursor);
      cursor = indexed.get(cursor)?.parentCategoryId;
    }
    return cursor == null;
  });
}

export function eligibleGroupingComponents(categories: readonly TransactionCategory[], parentId: number | null, editingId?: number) {
  if (parentId != null && editingId === undefined) return [];
  const indexed = new Map(categories.map((category) => [category.id, category]));
  function reaches(id: number, target: number, visited: Set<number>): boolean {
    if (id === target) return true;
    if (visited.has(id)) return false;
    visited.add(id);
    return (indexed.get(id)?.components ?? []).some((candidate) => reaches(candidate.categoryId, target, visited));
  }
  return categories.filter((category) => (category.parentCategoryId ?? null) === (parentId == null ? null : editingId)
    && (editingId === undefined || !reaches(category.id, editingId, new Set())));
}

export function groupingRequest(draft: SaveGroupingCategoryRequest, categories: readonly TransactionCategory[], editingId?: number):
  { request: SaveGroupingCategoryRequest } | { error: string } {
  const name = draft.name.trim();
  if (!name || name.length > 120) return { error: 'Enter a category name of 1 to 120 characters.' };
  if (categories.some((category) => category.id !== editingId && key(category.name) === key(name))) {
    return { error: 'A grouping category with this name already exists.' };
  }
  if (draft.parentCategoryId != null && !eligibleGroupingParents(categories, editingId).some((item) => item.id === draft.parentCategoryId)) {
    return { error: 'Choose a valid parent category.' };
  }
  const include = [...new Set(draft.componentCategoryIds)];
  const exclude = [...new Set(draft.excludedComponentCategoryIds)];
  const available = new Set(eligibleGroupingComponents(categories, draft.parentCategoryId, editingId).map((item) => item.id));
  if ([...include, ...exclude].some((id) => !available.has(id))) return { error: 'Choose categories available for this grouping.' };
  if (include.some((id) => exclude.includes(id))) return { error: 'A category cannot be both included and excluded.' };
  if (!draft.rules.length && !include.length) return { error: exclude.length
    ? 'Include a category or add a rule before adding exclusions.' : 'Add a matching rule or include a category.' };
  const rules: GroupingCategoryRuleInput[] = [];
  const conditions = new Set<string>();
  for (const rule of draft.rules) {
    const error = validateGroupingRule(rule);
    if (error) return { error };
    const descriptionValue = rule.descriptionValue?.trim() || null;
    const normalized = {
      provider: rule.provider.trim(), category: rule.category?.trim() || null, descriptionValue,
      descriptionMatchType: descriptionValue ? rule.descriptionMatchType : null, name: rule.name?.trim() || null,
    };
    const condition = JSON.stringify([key(normalized.provider), key(normalized.category), key(descriptionValue), normalized.descriptionMatchType]);
    if (conditions.has(condition)) return { error: 'Matching rules must be distinct.' };
    conditions.add(condition);
    rules.push(normalized);
  }
  return { request: { ...draft, name, icon: draft.icon.trim() || 'category', componentCategoryIds: include,
    excludedComponentCategoryIds: exclude, rules } };
}

export function filterGroupingCategories(categories: readonly TransactionCategory[], search: string) {
  const query = key(search);
  return categories.filter((category) => key(category.name).includes(query));
}
