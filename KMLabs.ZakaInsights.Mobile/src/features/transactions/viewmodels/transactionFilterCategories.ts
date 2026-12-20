import type { CustomTransactionCategory } from '../models/CustomTransactionCategory';

export interface FilterCategoryChoice {
  name: string;
  icon?: string | null;
}
export interface FilterCategoryChoices {
  bank: FilterCategoryChoice[];
  custom: FilterCategoryChoice[];
}

export const categoryPickerKey = (name: string) => name.trim().toLowerCase();

/** Bank options follow the caller's provider/account scope; custom definitions are global. */
export function partitionFilterCategories(names: readonly string[], customCategories: readonly CustomTransactionCategory[]): FilterCategoryChoices {
  const custom = new Map<string, FilterCategoryChoice>();
  for (const category of customCategories) {
    const name = category.name.trim();
    const key = categoryPickerKey(name);
    if (key && key !== 'no category' && !custom.has(key)) custom.set(key, { name, icon: category.icon });
  }
  const bank = new Map<string, FilterCategoryChoice>();
  for (const raw of names) {
    if (typeof raw !== 'string') continue;
    const name = raw.trim();
    const key = categoryPickerKey(name);
    if (key && !custom.has(key) && !bank.has(key)) bank.set(key, { name });
  }
  const sorted = (items: Map<string, FilterCategoryChoice>) => [...items.values()].sort((a, b) => a.name.localeCompare(b.name, 'en-ZA'));
  return { bank: sorted(bank), custom: sorted(custom) };
}

export function categoryPickerNames(choices: FilterCategoryChoices): string[] {
  return [...choices.bank, ...choices.custom].map(({ name }) => name);
}

export function categoryPickerHasSelection(choices: FilterCategoryChoices | undefined, selected: string | undefined, allowAny = false): boolean {
  return selected === '' && allowAny || selected !== undefined && Boolean(choices &&
    categoryPickerNames(choices).some((name) => categoryPickerKey(name) === categoryPickerKey(selected)));
}
