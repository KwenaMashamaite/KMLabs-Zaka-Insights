import type { BankCategoryIcon } from '../models/BankCategoryIcon';
import type { SaveTransferRuleRequest } from '../models/SaveTransferRuleRequest';
import type { UpdateNameRuleRequest } from '../models/UpdateNameRuleRequest';
import type { PersonalTransferRule } from '../models/PersonalTransferRule';
import type { SystemTransferRule } from '../models/SystemTransferRule';
import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError, AppError, errorFromHttpStatus, safeServerMessage, toAppError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import {
  CustomTransactionCategory,
  ProviderCategory,
  ProviderTransactionQuery,
  SaveSplitRequest,
  SaveSplitChildRequest,
  TransactionAccount,
  TransactionCategory,
  TransactionCategoryRuleOptions,
  TransactionFilter,
  TransactionNameRule,
  TransactionOverrideHistoryEntry,
  TransactionOverrideRule,
  TransactionQueryResult,
  TransactionRecord,
  TransactionApiResponse,
  UpdateCategoryOverrideRequest,
  UpdateDescriptionOverrideRequest,
  UpdateNameRequest,
} from '../models/TransactionApiTypes';
import type { GroupingCategoryRule } from '../models/GroupingCategoryRule';
import type { SaveGroupingCategoryRequest } from '../models/SaveGroupingCategoryRequest';
import { ITransactionsApiClient } from './ITransactionsApiClient';

export class TransactionsApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(statusCode >= 400 ? errorFromHttpStatus(statusCode, message).message : safeServerMessage(message) ?? 'The request could not be completed.');
    this.name = 'TransactionsApiError';
    this.statusCode = statusCode;
  }
}

export class TransactionsApiClient implements ITransactionsApiClient {
  public constructor(private readonly httpClient: ApiHttpClient) {}

  public async getAccounts(signal: AbortSignal): Promise<TransactionAccount[]> {
    return this.requireData(await this.request<TransactionAccount[]>('/api/financial-data/accounts', 'GET', undefined, signal), 'Accounts were not returned by the API.');
  }

  public async queryTransactions(queries: ProviderTransactionQuery[], signal: AbortSignal): Promise<TransactionQueryResult> {
    return this.requireData(
      await this.request<TransactionQueryResult>('/api/financial-data/transactions/query', 'POST', { queries }, signal),
      'Transactions were not returned by the API.',
    );
  }

  public async savePersonalTransferRule(id: number | undefined, request: SaveTransferRuleRequest, signal: AbortSignal): Promise<PersonalTransferRule> {
    const path = '/api/financial-data/transfer-rules' + (id === undefined ? '' : '/' + id);
    const updated = this.requireData(await this.request<PersonalTransferRule>(path, id === undefined ? 'POST' : 'PUT', request, signal),
      'Transfer rule was not returned after saving.');
    if (!Number.isInteger(updated.id) || updated.id < 1 || (id !== undefined && updated.id !== id)) throw new Error('Transfer rule identity was not confirmed.');
    return updated;
  }

  public async deletePersonalTransferRule(ruleId: number, signal: AbortSignal): Promise<void> {
    if (!Number.isInteger(ruleId) || ruleId <= 0) throw new Error('Invalid transfer rule.');
    const result = await this.request<object>('/api/financial-data/transfer-rules/' + ruleId, 'DELETE', undefined, signal);
    this.requireData(result, 'Transfer rule deletion was not confirmed.');
  }

  public async getPersonalTransferRules(signal: AbortSignal): Promise<PersonalTransferRule[]> {
    return this.requireData(await this.request<PersonalTransferRule[]>('/api/financial-data/transfer-rules', 'GET', undefined, signal), 'Transfer rules were not returned by the API.');
  }

  public async getSystemTransferRules(signal: AbortSignal): Promise<SystemTransferRule[]> {
    return this.requireData(await this.request<SystemTransferRule[]>('/api/financial-data/system-transfer-rules', 'GET', undefined, signal), 'System transfer rules were not returned by the API.');
  }

  public async getProviderCategories(provider: string, signal: AbortSignal): Promise<ProviderCategory[]> {
    return this.requireData(await this.request<ProviderCategory[]>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transaction-categories`, 'GET', undefined, signal), 'Categories were not returned by the API.');
  }

  public async getOverrideHistory(provider: string, transactionId: number, signal: AbortSignal): Promise<TransactionOverrideHistoryEntry[]> {
    return this.requireData(await this.request<TransactionOverrideHistoryEntry[]>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/override-history`, 'GET', undefined, signal), 'Override history was not returned by the API.');
  }

  public async getOverrideRules(signal: AbortSignal): Promise<TransactionOverrideRule[]> {
    return this.requireData(await this.request<TransactionOverrideRule[]>('/api/financial-data/transaction-override-rules', 'GET', undefined, signal), 'Import rules were not returned by the API.');
  }

  public async removeOverrideRule(provider: string, ruleId: number, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transaction-override-rules/${ruleId}`, 'DELETE', undefined, signal);
  }

  public async updateNameRule(provider: string, id: number, request: UpdateNameRuleRequest, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transaction-name-rules/${id}`, 'PUT', request, signal);
  }

  public async deleteNameRule(provider: string, id: number, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transaction-name-rules/${id}`, 'DELETE', undefined, signal);
  }

  public async getNameRules(signal: AbortSignal): Promise<TransactionNameRule[]> {
    return this.requireData(await this.request<TransactionNameRule[]>('/api/financial-data/transaction-name-rules', 'GET', undefined, signal), 'Transaction name rules were not returned by the API.');
  }

  public async updateDescriptionOverride(provider: string, transactionId: number, request: UpdateDescriptionOverrideRequest, signal: AbortSignal): Promise<TransactionRecord> {
    return this.requireData(
      await this.request<TransactionRecord>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/description-override`, 'PUT', request, signal),
      'The updated transaction was not returned by the API.',
    );
  }

  public async removeDescriptionOverride(provider: string, transactionId: number, applyToMatchingTransactions: boolean, signal: AbortSignal): Promise<TransactionRecord> {
    return this.requireData(
      await this.request<TransactionRecord>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/description-override?applyToMatchingTransactions=${applyToMatchingTransactions}`, 'DELETE', undefined, signal),
      'The restored transaction was not returned by the API.',
    );
  }

  public async updateName(provider: string, transactionId: number, request: UpdateNameRequest, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/name`, 'PUT', request, signal);
  }

  public async updateCategoryOverride(provider: string, transactionId: number, request: UpdateCategoryOverrideRequest, signal: AbortSignal): Promise<TransactionRecord> {
    return this.requireData(
      await this.request<TransactionRecord>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/category-override`, 'PUT', request, signal),
      'The updated transaction was not returned by the API.',
    );
  }

  public async removeCategoryOverride(provider: string, transactionId: number, applyToMatchingTransactions: boolean, signal: AbortSignal): Promise<TransactionRecord> {
    return this.requireData(
      await this.request<TransactionRecord>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/category-override?applyToMatchingTransactions=${applyToMatchingTransactions}`, 'DELETE', undefined, signal),
      'The restored transaction was not returned by the API.',
    );
  }

  public async getSplit(provider: string, transactionId: number, signal: AbortSignal): Promise<TransactionRecord[]> {
    return this.requireData(
      await this.request<TransactionRecord[]>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/split`, 'GET', undefined, signal),
      'The transaction split was not returned by the API.',
    );
  }

  public async saveSplit(provider: string, transactionId: number, request: SaveSplitRequest, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/split`, 'PUT', request, signal);
  }

  public async updateSplitLine(provider: string, transactionId: number, request: SaveSplitChildRequest, signal: AbortSignal): Promise<TransactionRecord> {
    return this.requireData(
      await this.request<TransactionRecord>(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/split-child`, 'PUT', request, signal),
      'The updated split line was not returned by the API.',
    );
  }

  public async removeSplit(provider: string, transactionId: number, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/financial-data/providers/${encodeURIComponent(provider)}/transactions/${transactionId}/split`, 'DELETE', undefined, signal);
  }

  public async getCategories(signal: AbortSignal): Promise<TransactionCategory[]> {
    return this.requireData(await this.request<TransactionCategory[]>('/api/transaction-categories', 'GET', undefined, signal), 'Transaction categories were not returned by the API.');
  }

  public async createGroupingCategory(request: SaveGroupingCategoryRequest, signal: AbortSignal): Promise<TransactionCategory> {
    return this.requireData(await this.request<TransactionCategory>('/api/transaction-categories', 'POST', request, signal), 'The grouping category was not created.');
  }

  public async updateGroupingCategory(id: number, request: SaveGroupingCategoryRequest, signal: AbortSignal): Promise<TransactionCategory> {
    return this.requireData(await this.request<TransactionCategory>(`/api/transaction-categories/${id}`, 'PUT', request, signal), 'The grouping category was not updated.');
  }

  public async deleteGroupingCategory(id: number, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/transaction-categories/${id}`, 'DELETE', undefined, signal);
  }

  public async getGroupingCategoryRules(id: number, signal: AbortSignal): Promise<GroupingCategoryRule[]> {
    return this.requireData(await this.request<GroupingCategoryRule[]>(`/api/transaction-categories/${id}/effective-rules`, 'GET', undefined, signal), 'Effective rules were not returned by the API.');
  }

  public async queryGroupingCategory(id: number, filter: TransactionFilter, signal: AbortSignal): Promise<TransactionQueryResult> {
    return this.requireData(await this.request<TransactionQueryResult>(`/api/transaction-categories/${id}/transactions/query`, 'POST', filter, signal), 'Grouping category transactions were not returned by the API.');
  }

  public async getCategoryOptions(signal: AbortSignal, provider?: string): Promise<TransactionCategoryRuleOptions[]> {
    const filter = provider ? `&provider=${encodeURIComponent(provider)}` : '';
    return this.requireData(
      await this.request<TransactionCategoryRuleOptions[]>(`/api/transaction-categories/rule-options?includeDescriptions=false${filter}`, 'GET', undefined, signal),
      'Category options were not returned by the API.',
    );
  }

  public async getCategoryRuleOptions(signal: AbortSignal): Promise<TransactionCategoryRuleOptions[]> {
    return this.requireData(await this.request<TransactionCategoryRuleOptions[]>('/api/transaction-categories/rule-options', 'GET', undefined, signal), 'Category rule options were not returned by the API.');
  }

  public async getBankCategoryIcons(signal: AbortSignal): Promise<BankCategoryIcon[]> {
    const icons = this.requireData(await this.request<BankCategoryIcon[]>('/api/transaction-categories/bank-icons', 'GET', undefined, signal),
      'Bank category icons were not returned by the API.');
    if (!Array.isArray(icons) || icons.some((entry) => !entry || typeof entry.category !== 'string' ||
      (entry.icon !== null && typeof entry.icon !== 'string'))) {
      throw new TransactionsApiError('The bank category icon response is incomplete.', 200);
    }
    return icons;
  }

  public async saveBankCategoryIcon(category: string, icon: string | null, signal: AbortSignal): Promise<BankCategoryIcon> {
    return this.requireData(await this.request<BankCategoryIcon>('/api/transaction-categories/bank-icons', 'PUT', { category, icon }, signal),
      'The bank category icon was not saved.');
  }

  public async getCustomCategories(signal: AbortSignal): Promise<CustomTransactionCategory[]> {
    return this.requireData(await this.request<CustomTransactionCategory[]>('/api/transaction-categories/custom', 'GET', undefined, signal), 'Custom categories were not returned by the API.');
  }

  public async createCustomCategory(name: string, signal: AbortSignal, icon?: string): Promise<CustomTransactionCategory> {
    return this.requireData(await this.request<CustomTransactionCategory>('/api/transaction-categories/custom', 'POST', { name, ...(icon ? { icon } : {}) }, signal), 'The custom category was not created.');
  }

  public async renameCustomCategory(id: number, name: string, signal: AbortSignal, icon?: string): Promise<CustomTransactionCategory> {
    return this.requireData(await this.request<CustomTransactionCategory>(`/api/transaction-categories/custom/${id}`, 'PUT', { name, ...(icon ? { icon } : {}) }, signal), 'The custom category was not updated.');
  }

  public async deleteCustomCategory(id: number, signal: AbortSignal): Promise<void> {
    await this.mutate(`/api/transaction-categories/custom/${id}`, 'DELETE', undefined, signal);
  }

  private async mutate(path: string, method: 'PUT' | 'DELETE', body: unknown, signal: AbortSignal): Promise<void> {
    await this.request<unknown>(path, method, body, signal);
  }

  private async request<T>(path: string, method: 'GET' | 'POST' | 'PUT' | 'DELETE', body: unknown, signal: AbortSignal): Promise<TransactionApiResponse<T>> {
    try {
      const response = await this.httpClient.request(path, method, body, signal);
      const payload = await this.readResponse<T>(response);

      if (!response.ok || !payload.success) {
        throw new TransactionsApiError(payload.message || 'The transaction request could not be completed.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof AppError || (error instanceof Error && error.name === 'AbortError')) {
        throw error;
      }

      if (error instanceof TransactionsApiError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new TransactionsApiError(error.message, error.statusCode);
      }

      throw toAppError(error);
    }
  }

  private async readResponse<T>(response: ApiHttpResponse): Promise<TransactionApiResponse<T>> {
    const raw = response.body;
    const normalized = raw.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { success: response.ok, message: response.statusText };
    }

    try {
      return JSON.parse(normalized) as TransactionApiResponse<T>;
    } catch {
      const contentType = response.contentType;
      if (contentType.includes('text/html') || normalized.startsWith('<')) {
        throw new TransactionsApiError(`The API returned an HTML response (HTTP ${response.status}). Check the ngrok tunnel and API status.`, response.status);
      }

      throw new TransactionsApiError(`The API returned an invalid response (HTTP ${response.status}).`, response.status);
    }
  }

  private requireData<T>(response: TransactionApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new TransactionsApiError(message, 200);
    }

    return response.data;
  }
}
