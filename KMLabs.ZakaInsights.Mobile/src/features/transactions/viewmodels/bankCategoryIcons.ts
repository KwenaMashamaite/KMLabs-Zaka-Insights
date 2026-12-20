import type { BankCategoryIcon } from '../models/BankCategoryIcon';

export const bankCategoryIconKey = (category: string) => category.trim().toLowerCase();

export function bankCategoryIconFor(icons: readonly BankCategoryIcon[], category: string) {
  return icons.find((entry) => bankCategoryIconKey(entry.category) === bankCategoryIconKey(category))?.icon ?? null;
}

export function replaceBankCategoryIcon(icons: readonly BankCategoryIcon[], saved: BankCategoryIcon) {
  const remaining = icons.filter((entry) => bankCategoryIconKey(entry.category) !== bankCategoryIconKey(saved.category));
  return saved.icon ? [...remaining, saved] : remaining;
}
