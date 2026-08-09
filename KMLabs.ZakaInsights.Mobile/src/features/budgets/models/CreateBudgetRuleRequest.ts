import { DescriptionMatchType } from './DescriptionMatchType';

export interface CreateBudgetRuleRequest {
  provider?: string | null;
  category?: string | null;
  descriptionValue?: string | null;
  descriptionMatchType?: DescriptionMatchType | null;
  name?: string | null;
}
