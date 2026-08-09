export interface TransactionCategory {
  id: number;
  name: string;
  icon: string;
  createdAtUtc: string;
  parentCategoryId?: number | null;
  parentCategoryName?: string | null;
  rules?: unknown[];
  components?: unknown[];
  parents?: unknown[];
  subcategories?: TransactionCategory[];
}
