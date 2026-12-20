import type { CustomTransactionCategory } from '../models/CustomTransactionCategory';

export interface FilterCategoryChoice {
  name: string;
  icon?: string | null;
}
export interface FilterCategoryChoices {
  bank: FilterCategoryChoice[];
  custom: FilterCategoryChoice[];
}

export function partitionFilterCategories(names: readonly string[], customCategories: readonly CustomTransactionCategory[]): FilterCategoryChoices {
  const custom = new Map(customCategories.map((category) => [category.name.trim().toLowerCase(), category]));
  const bank: FilterCategoryChoice[] = [];
  const own: FilterCategoryChoice[] = [];
  for (const name of names) {
    const category = custom.get(name.trim().toLowerCase());
    if (category) own.push({ name, icon: category.icon });
    else bank.push({ name });
  }
  return { bank, custom: own };
}
