import { DescriptionMatchType } from './DescriptionMatchType';

export interface BudgetRule {
  id: number;
  provider?: string | null;
  category?: string | null;
  descriptionValue?: string | null;
  descriptionMatchType?: DescriptionMatchType | null;
  name?: string | null;
}
