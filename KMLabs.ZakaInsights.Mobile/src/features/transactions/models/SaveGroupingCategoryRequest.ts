import type { GroupingCategoryRuleInput } from './GroupingCategoryRule';

export interface SaveGroupingCategoryRequest {
  name: string;
  icon: string;
  parentCategoryId: number | null;
  componentCategoryIds: number[];
  excludedComponentCategoryIds: number[];
  rules: GroupingCategoryRuleInput[];
}
