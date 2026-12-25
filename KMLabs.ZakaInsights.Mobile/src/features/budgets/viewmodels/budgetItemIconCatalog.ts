import {
  findCustomCategoryIcon,
  searchCustomCategoryIcons,
  type CustomCategoryIconOption,
} from '../../transactions/viewmodels/customCategoryIconCatalog';
import { defaultBudgetIconKey, resolveBudgetIcon } from './budgetIconCatalog';

export const findBudgetItemIcon = findCustomCategoryIcon;
export const searchBudgetItemIcons = searchCustomCategoryIcons;

export function resolveBudgetItemIcon(key?: string | null): CustomCategoryIconOption {
  return findBudgetItemIcon(key) ?? findBudgetItemIcon(defaultBudgetIconKey) ?? resolveBudgetIcon(key);
}
