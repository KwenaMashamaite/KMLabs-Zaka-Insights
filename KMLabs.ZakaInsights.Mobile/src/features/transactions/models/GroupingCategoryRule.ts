export type GroupingDescriptionMatch = 1 | 2 | 3;

export interface GroupingCategoryRuleInput {
  provider: string;
  category: string | null;
  descriptionValue: string | null;
  descriptionMatchType: GroupingDescriptionMatch | null;
  name: string | null;
}

export interface GroupingCategoryRule extends GroupingCategoryRuleInput {
  id: number;
  isExcluded?: boolean;
}
