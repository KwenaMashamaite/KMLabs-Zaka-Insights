import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError, AppError, errorFromHttpStatus, safeServerMessage, toAppError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import { Budget } from '../models/Budget';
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

  public async getBudgets(signal: AbortSignal): Promise<Budget[]> {
    return this.requireData(await this.request<Budget[]>('/api/budgets', 'GET', undefined, signal), 'Budgets were not returned by the API.');
  }

  public async getBudgetItems(budgetMonth: string | undefined, name: string | undefined, signal: AbortSignal): Promise<BudgetItem[]> {
    const query = new URLSearchParams();
    if (budgetMonth) {
      query.set('budgetMonth', budgetMonth);
    }
    if (name) {
      query.set('name', name);
    }

    const path = `/api/budgets/items${query.toString() ? `?${query.toString()}` : ''}`;
    return this.requireData(await this.request<BudgetItem[]>(path, 'GET', undefined, signal), 'Budget items were not returned by the API.');
  }

  public async getBudgetPeriodProposal(budgetMonth: string, signal: AbortSignal): Promise<BudgetPeriodProposal> {
    return this.requireData(await this.request<BudgetPeriodProposal>(`/api/budgets/proposal?budgetMonth=${encodeURIComponent(budgetMonth)}`, 'GET', undefined, signal), 'The budget period proposal was not returned by the API.');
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
    return this.requireData(await this.request<BudgetTransaction[]>(`/api/budgets/items/${id}/transactions`, 'GET', undefined, signal), 'Budget transactions were not returned by the API.');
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
