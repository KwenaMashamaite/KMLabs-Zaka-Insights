import { CreateBudgetRuleRequest } from './CreateBudgetRuleRequest';

export interface CreateBudgetItemRequest {
  name: string;
  amount: number;
  budgetId: number;
  budgetMonth: string;
  fromDate?: string | null;
  toDate?: string | null;
  isRecurring: boolean;
  isMinimumAmount: boolean;
  transactionCategoryId?: number | null;
  rules: CreateBudgetRuleRequest[];
  componentBudgetItemIds: number[];
  excludedComponentBudgetItemIds: number[];
  icon?: string | null;
}
