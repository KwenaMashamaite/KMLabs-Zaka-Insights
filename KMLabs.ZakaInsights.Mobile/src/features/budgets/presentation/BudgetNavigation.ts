import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';

export type BudgetStackParamList = {
  BudgetItemDetail: { budget: Budget; budgetItem: BudgetItem; items: BudgetItem[] };
  BudgetItemForm: { budget: Budget; budgetItem?: BudgetItem; items: BudgetItem[] };
  BudgetPeriodForm: { budget?: Budget; budgets: Budget[] };
  ManagedBudgetItems: { budget: Budget };
  Overview: { savedBudgetKey?: string; savedBudgetMonth?: string; editedBudget?: boolean; savedItemId?: number; savedItemName?: string; itemBudgetKey?: string } | undefined;
};
