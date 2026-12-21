import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError, AppError, errorFromHttpStatus, safeServerMessage, toAppError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import { Budget } from '../models/Budget';
import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import type { CurrentBudget } from '../models/CurrentBudget';
import { BudgetApiResponse } from '../models/BudgetApiResponse';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetPeriodProposal } from '../models/BudgetPeriodProposal';
import { BudgetRuleOptions } from '../models/BudgetRuleOptions';
import { BudgetTransaction } from '../models/BudgetTransaction';
import { CreateBudgetItemRequest } from '../models/CreateBudgetItemRequest';
import { CreateBudgetRequest } from '../models/CreateBudgetRequest';
import { UpdateBudgetItemRequest } from '../models/UpdateBudgetItemRequest';
import { UpdateBudgetRequest } from '../models/UpdateBudgetRequest';
import { BudgetTransactionCategory } from '../models/BudgetTransactionCategory';
import { IBudgetsApiClient } from './IBudgetsApiClient';

export class BudgetsApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(statusCode >= 400 ? errorFromHttpStatus(statusCode, message).message : safeServerMessage(message) ?? 'The request could not be completed.');
    this.name = 'BudgetsApiError';
    this.statusCode = statusCode;
  }
}

export class BudgetsApiClient implements IBudgetsApiClient {
  public constructor(private readonly httpClient: ApiHttpClient) {}

  public async getBudgetPeriods(signal: AbortSignal): Promise<BudgetPeriodOption[]> {
    return this.requireData(await this.request<BudgetPeriodOption[]>('/api/budgets/periods', 'GET', undefined, signal), 'Budget periods were not returned by the API.');
  }

  public async getBudgetPeriod(id: number, month: string, signal: AbortSignal): Promise<Budget | null> {
    return this.getScopedRecord<Budget>(`/api/budgets/periods/${id}?budgetMonth=${encodeURIComponent(month)}`, signal);
  }

  public async getBudgetItems(periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem[]> {
    return this.requireData(await this.request<BudgetItem[]>(`/api/budgets/items?${this.scope(periodId, month)}`, 'GET', undefined, signal), 'Budget items were not returned by the API.');
  }

  public async getBudgetItem(id: number, periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem | null> {
    return this.getScopedRecord<BudgetItem>(`/api/budgets/items/${id}?${this.scope(periodId, month)}`, signal);
  }

  public async getBudgetItemHistory(id: number, periodId: number, month: string, signal: AbortSignal): Promise<BudgetItem[]> {
    return this.requireData(await this.request<BudgetItem[]>(`/api/budgets/items/${id}/history?${this.scope(periodId, month)}`, 'GET', undefined, signal), 'Budget history was not returned by the API.');
  }

  public async getCurrentBudget(signal: AbortSignal): Promise<CurrentBudget> {
    return this.requireData(await this.request<CurrentBudget>('/api/budgets/current', 'GET', undefined, signal), 'The current budget was not returned by the API.');
  }

  private scope(periodId: number, month: string): string {
    return new URLSearchParams({ budgetId: String(periodId), budgetMonth: month }).toString();
  }

  private async getScopedRecord<T>(path: string, signal: AbortSignal): Promise<T | null> {
    try {
      return this.requireData(await this.request<T>(path, 'GET', undefined, signal), 'The budget record was not returned by the API.');
    } catch (error) {
      if ((error instanceof BudgetsApiError || error instanceof ApiHttpError || error instanceof AppError) && error.statusCode === 404) return null;
      throw error;
    }
  }

  public async getBudgetPeriodProposal(budgetMonth: string, signal: AbortSignal): Promise<BudgetPeriodProposal> {
    return this.requireData(await this.request<BudgetPeriodProposal>(`/api/budgets/proposal?budgetMonth=${encodeURIComponent(budgetMonth)}`, 'GET', undefined, signal), 'The budget period proposal was not returned by the API.');
  }

  public getCustomCategories(signal: AbortSignal) {
    return new TransactionsApiClient(this.httpClient).getCustomCategories(signal);
  }

  public async getRuleOptions(signal: AbortSignal): Promise<BudgetRuleOptions[]> {
    return this.requireData(await this.request<BudgetRuleOptions[]>('/api/budgets/rule-options', 'POST', {}, signal), 'Budget matching options were not returned by the API.');
  }

  public async getTransactionCategories(signal: AbortSignal): Promise<BudgetTransactionCategory[]> {
    return this.requireData(await this.request<BudgetTransactionCategory[]>('/api/transaction-categories', 'GET', undefined, signal), 'Transaction categories were not returned by the API.');
  }

  public async createBudget(request: CreateBudgetRequest, signal: AbortSignal): Promise<Budget[]> {
    return this.requireData(await this.request<Budget[]>('/api/budgets', 'POST', request, signal), 'The budget period could not be created.');
  }

  public async updateBudget(id: number, request: UpdateBudgetRequest, signal: AbortSignal): Promise<Budget[]> {
    return this.requireData(await this.request<Budget[]>(`/api/budgets/${id}`, 'PUT', request, signal), 'The budget period could not be updated.');
  }

  public async deleteBudget(id: number, signal: AbortSignal): Promise<void> {
    await this.request<unknown>(`/api/budgets/${id}`, 'DELETE', undefined, signal);
  }

  public async finalizeBudget(id: number, signal: AbortSignal): Promise<Budget> {
    return this.requireData(await this.request<Budget>(`/api/budgets/${id}/finalize`, 'POST', {}, signal), 'The budget could not be finalized.');
  }

  public async createBudgetItem(request: CreateBudgetItemRequest, signal: AbortSignal): Promise<BudgetItem> {
    return this.requireData(await this.request<BudgetItem>('/api/budgets/items', 'POST', request, signal), 'The budget item could not be created.');
  }

  public async updateBudgetItem(id: number, request: UpdateBudgetItemRequest, signal: AbortSignal): Promise<BudgetItem> {
    return this.requireData(await this.request<BudgetItem>(`/api/budgets/items/${id}`, 'PUT', request, signal), 'The budget item could not be updated.');
  }

  public async deleteBudgetItem(id: number, signal: AbortSignal): Promise<void> {
    await this.request<unknown>(`/api/budgets/items/${id}`, 'DELETE', undefined, signal);
  }

  public async getBudgetItemTransactions(id: number, signal: AbortSignal): Promise<BudgetTransaction[]> {
    return this.requireData(await this.request<BudgetTransaction[]>(`/api/budgets/items/${id}/transactions?includeLedgerTransaction=true`, 'GET', undefined, signal), 'Budget transactions were not returned by the API.');
  }

  private async request<T>(path: string, method: 'DELETE' | 'GET' | 'POST' | 'PUT', body: unknown, signal: AbortSignal): Promise<BudgetApiResponse<T>> {
    try {
      const response = await this.httpClient.request(path, method, body, signal);
      const payload = this.readResponse<T>(response);
      if (!response.ok || !payload.success) {
        throw new BudgetsApiError(payload.message || 'The budget request could not be completed.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof AppError || (error instanceof Error && error.name === 'AbortError')) {
        throw error;
      }
      if (error instanceof BudgetsApiError) {
        throw error;
      }
      if (error instanceof ApiHttpError) {
        throw new BudgetsApiError(error.message, error.statusCode);
      }
      throw toAppError(error);
    }
  }

  private readResponse<T>(response: ApiHttpResponse): BudgetApiResponse<T> {
    const normalized = response.body.replace(/^\uFEFF/, '').trim();
    if (!normalized) {
      return { message: response.statusText, success: response.ok };
    }

    try {
      return JSON.parse(normalized) as BudgetApiResponse<T>;
    } catch {
      if (response.contentType.includes('text/html') || normalized.startsWith('<')) {
        throw new BudgetsApiError(`The API returned an HTML response (HTTP ${response.status}). Check the ngrok tunnel and API status.`, response.status);
      }
      throw new BudgetsApiError(`The API returned an invalid response (HTTP ${response.status}).`, response.status);
    }
  }

  private requireData<T>(response: BudgetApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new BudgetsApiError(message, 200);
    }
    return response.data;
  }
}
