import type { GroupingCategoryComponent } from './GroupingCategoryComponent';
import type { GroupingCategoryRule } from './GroupingCategoryRule';

export interface TransactionCategory {
  id: number;
  name: string;
  icon: string;
  createdAtUtc: string;
  parentCategoryId?: number | null;
  parentCategoryName?: string | null;
  rules?: GroupingCategoryRule[];
  components?: GroupingCategoryComponent[];
  parents?: GroupingCategoryComponent[];
  subcategories?: GroupingCategoryComponent[];
}
