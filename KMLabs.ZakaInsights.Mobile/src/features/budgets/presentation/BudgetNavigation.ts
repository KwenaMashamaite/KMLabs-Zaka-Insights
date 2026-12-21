import type { TransactionStackParamList } from '../../transactions/models/TransactionNavigation';
import type { TransactionActionRoute } from '../../transactions/viewmodels/transactionActions';
import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import type { RecordReturnTab } from '../../../application/navigation/workspaceBack';
import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';

export type BudgetStackParamList = Pick<TransactionStackParamList, TransactionActionRoute> & {
  BudgetItemDetail: { budget: Budget; budgetItem: BudgetItem; returnTab?: RecordReturnTab };
  BudgetReference: { title: string; subtitle: string; facts: Array<{ label: string; value: string }> };
  BudgetCategorySetup: { categoryId: number };
  BudgetItemForm: { budget: Budget; budgetItem?: BudgetItem; items?: BudgetItem[] };
  BudgetPeriodForm: { budget?: Budget; budgets: BudgetPeriodOption[] };
  Overview: { linkedBudgetKey?: string; linkedBudgetRequestId?: number; savedBudgetKey?: string; savedBudgetMonth?: string; editedBudget?: boolean; savedItemId?: number; savedItemName?: string; itemBudgetKey?: string; removedItemName?: string } | undefined;
};
