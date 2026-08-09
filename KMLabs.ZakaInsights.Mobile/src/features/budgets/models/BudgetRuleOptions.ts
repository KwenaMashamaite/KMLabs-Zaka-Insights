import { BudgetDescriptionGroup } from './BudgetDescriptionGroup';

export interface BudgetRuleOptions {
  provider: string;
  categories: string[];
  descriptions: string[];
  descriptionsByCategory: BudgetDescriptionGroup[];
}
