import type { RecordReturnTab } from '../../../application/navigation/workspaceBack';
import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetTransaction } from '../models/BudgetTransaction';

export type BudgetStackParamList = {
  BudgetItemDetail: { budget: Budget; budgetItem: BudgetItem; returnTab?: RecordReturnTab };
  BudgetReference: { title: string; subtitle: string; facts: Array<{ label: string; value: string }> };
  BudgetTransactionDetail: { transaction: BudgetTransaction; itemName: string };
  BudgetItemForm: { budget: Budget; budgetItem?: BudgetItem; items: BudgetItem[] };
  BudgetPeriodForm: { budget?: Budget; budgets: Budget[] };
  ManagedBudgetItems: { budget: Budget; returnTab?: RecordReturnTab };
  Overview: { linkedBudgetKey?: string; savedBudgetKey?: string; savedBudgetMonth?: string; editedBudget?: boolean; savedItemId?: number; savedItemName?: string; itemBudgetKey?: string; removedItemName?: string } | undefined;
};
