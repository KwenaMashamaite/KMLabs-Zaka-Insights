import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetPeriodProposal } from '../models/BudgetPeriodProposal';
import { BudgetRuleOptions } from '../models/BudgetRuleOptions';
import { BudgetTransaction } from '../models/BudgetTransaction';
import { CreateBudgetItemRequest } from '../models/CreateBudgetItemRequest';
import { CreateBudgetRequest } from '../models/CreateBudgetRequest';
import { UpdateBudgetItemRequest } from '../models/UpdateBudgetItemRequest';
import { UpdateBudgetRequest } from '../models/UpdateBudgetRequest';
import { BudgetTransactionCategory } from '../models/BudgetTransactionCategory';

export interface IBudgetsApiClient {
  createBudget(request: CreateBudgetRequest, signal: AbortSignal): Promise<Budget[]>;
  createBudgetItem(request: CreateBudgetItemRequest, signal: AbortSignal): Promise<BudgetItem>;
  deleteBudgetItem(id: number, signal: AbortSignal): Promise<void>;
  finalizeBudget(id: number, signal: AbortSignal): Promise<Budget>;
  getBudgetItems(budgetMonth: string | undefined, name: string | undefined, signal: AbortSignal): Promise<BudgetItem[]>;
  getBudgets(signal: AbortSignal): Promise<Budget[]>;
  getBudgetItemTransactions(id: number, signal: AbortSignal): Promise<BudgetTransaction[]>;
  getBudgetPeriodProposal(budgetMonth: string, signal: AbortSignal): Promise<BudgetPeriodProposal>;
  getRuleOptions(signal: AbortSignal): Promise<BudgetRuleOptions[]>;
  getTransactionCategories(signal: AbortSignal): Promise<BudgetTransactionCategory[]>;
  updateBudget(id: number, request: UpdateBudgetRequest, signal: AbortSignal): Promise<Budget[]>;
  updateBudgetItem(id: number, request: UpdateBudgetItemRequest, signal: AbortSignal): Promise<BudgetItem>;
}
