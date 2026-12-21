import type { CustomTransactionCategory } from '../../transactions/models/CustomTransactionCategory';
import { Budget } from '../models/Budget';
import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import type { CurrentBudget } from '../models/CurrentBudget';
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
  deleteBudget(id: number, signal: AbortSignal): Promise<void>;
  finalizeBudget(id: number, signal: AbortSignal): Promise<Budget>;
  getBudgetPeriods(signal: AbortSignal): Promise<BudgetPeriodOption[]>;
  getBudgetPeriod(id: number, month: string, signal: AbortSignal): Promise<Budget | null>;
  getBudgetItems(periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem[]>;
  getBudgetItem(id: number, periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem | null>;
  getBudgetItemHistory(id: number, periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem[]>;
  getCurrentBudget(signal: AbortSignal): Promise<CurrentBudget>;
  getBudgetItemTransactions(id: number, signal: AbortSignal): Promise<BudgetTransaction[]>;
  getBudgetPeriodProposal(budgetMonth: string, signal: AbortSignal): Promise<BudgetPeriodProposal>;
  getCustomCategories(signal: AbortSignal): Promise<CustomTransactionCategory[]>;
  getRuleOptions(signal: AbortSignal): Promise<BudgetRuleOptions[]>;
  getTransactionCategories(signal: AbortSignal): Promise<BudgetTransactionCategory[]>;
  updateBudget(id: number, request: UpdateBudgetRequest, signal: AbortSignal): Promise<Budget[]>;
  updateBudgetItem(id: number, request: UpdateBudgetItemRequest, signal: AbortSignal): Promise<BudgetItem>;
}
