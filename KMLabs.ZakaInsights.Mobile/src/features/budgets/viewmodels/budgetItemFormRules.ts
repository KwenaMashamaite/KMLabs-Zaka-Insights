import type { CreateBudgetRuleRequest } from '../models/CreateBudgetRuleRequest';
import type { BudgetAmountEntryMode } from '../models/BudgetAmountEntryMode';

export function roundBudgetAmount(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

export function resolveBudgetAmount(mode: BudgetAmountEntryMode, amount: string, percentage: string, available: number): number {
  const input = (mode === 'amount' ? amount : percentage).trim();
  if (!/^(?:\d+(?:[.,]\d*)?|[.,]\d+)$/.test(input)) return 0;
  const value = Number(input.replace(',', '.'));
  if (!Number.isFinite(value) || value <= 0 || (mode === 'percentage' && value > 100)) return 0;
  return roundBudgetAmount(mode === 'percentage' ? value * available / 100 : value);
}

export function validateItemDates(from: string, to: string, periodStart: string, periodEnd: string): string | undefined {
  const isCalendarDate = (value: string) => {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
    const parsed = new Date(value + 'T00:00:00Z');
    return Number.isFinite(parsed.getTime()) && parsed.toISOString().slice(0, 10) === value;
  };
  if (!isCalendarDate(from) || !isCalendarDate(to)) return 'Choose valid start and end dates.';
  if (from > to) return 'Start date must not be after the end date.';
  if (from < periodStart.slice(0, 10) || to > periodEnd.slice(0, 10)) return 'Dates must be inside this budget period.';
}

export type ComponentTreatment = 'include' | 'exclude' | 'neither';

export function applyComponentTreatment(id: number, treatment: ComponentTreatment, included: number[], excluded: number[]) {
  return {
    included: treatment === 'include' ? [...included.filter((value) => value !== id), id] : included.filter((value) => value !== id),
    excluded: treatment === 'exclude' ? [...excluded.filter((value) => value !== id), id] : excluded.filter((value) => value !== id),
  };
}

export const budgetRuleCategoryKey = (name: string) => name.trim().toLowerCase();

export function sharedBankRuleCategories(
  providers: readonly string[],
  options: readonly { provider: string; categories: readonly string[] }[],
): string[] {
  return sharedProviderRuleValues(providers, (provider) => options.find((option) => option.provider === provider)?.categories ?? []);
}

export function sharedRuleDescriptions(
  providers: readonly string[],
  options: readonly {
    provider: string;
    descriptions: readonly string[];
    descriptionsByCategory: readonly { category: string; descriptions: readonly string[] }[];
  }[],
  category: string,
): string[] {
  const key = budgetRuleCategoryKey(category);
  return sharedProviderRuleValues(providers, (provider) => {
    const option = options.find((entry) => entry.provider === provider);
    if (!option) return [];
    if (!key) return option.descriptions;
    return option.descriptionsByCategory
      .filter((group) => budgetRuleCategoryKey(group.category) === key)
      .flatMap((group) => group.descriptions);
  }).sort((a, b) => a.localeCompare(b));
}

function sharedProviderRuleValues(providers: readonly string[], valuesFor: (provider: string) => readonly string[]): string[] {
  const [first, ...rest] = [...new Set(providers)];
  if (!first) return [];
  const common = new Map(valuesFor(first).filter((name) => name.trim()).map((name) => [budgetRuleCategoryKey(name), name.trim()]));
  for (const provider of rest) {
    const available = new Set(valuesFor(provider).map(budgetRuleCategoryKey));
    for (const key of common.keys()) {
      if (!available.has(key)) common.delete(key);
    }
  }
  return [...common.values()];
}

export function isBudgetRuleCategoryAvailable(
  name: string, bankCategories: readonly string[], customCategories: readonly { name: string }[],
): boolean {
  const key = budgetRuleCategoryKey(name);
  return !key || bankCategories.some((category) => budgetRuleCategoryKey(category) === key)
    || customCategories.some((category) => budgetRuleCategoryKey(category.name) === key);
}

export function isBudgetRuleValid(providers: string[], category: string, description: string, match: number | null, exactOptions: string[]): boolean {
  const value = description.trim();
  if (!providers.length || (!category.trim() && !value)) return false;
  if (!value) return true;
  if (match === 1) return exactOptions.some((option) => budgetRuleCategoryKey(option) === budgetRuleCategoryKey(value));
  return match === 2 || match === 3;
}

export function groupMatchingRules(rules: CreateBudgetRuleRequest[]) {
  const groups = new Map<string, { rule: CreateBudgetRuleRequest; indexes: number[]; providers: string[] }>();
  rules.forEach((rule, index) => {
    const key = JSON.stringify([rule.name ?? null, rule.category ?? null, rule.descriptionMatchType ?? null, rule.descriptionValue ?? null]);
    const group = groups.get(key) ?? { rule, indexes: [], providers: [] };
    group.indexes.push(index);
    if (rule.provider && !group.providers.includes(rule.provider)) group.providers.push(rule.provider);
    groups.set(key, group);
  });
  return [...groups.values()];
}
