import type { BankCategoryIcon } from '../models/BankCategoryIcon';
import type { SaveTransferRuleRequest } from '../models/SaveTransferRuleRequest';
import type { UpdateNameRuleRequest } from '../models/UpdateNameRuleRequest';
import type { PersonalTransferRule } from '../models/PersonalTransferRule';
import type { SystemTransferRule } from '../models/SystemTransferRule';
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
  UpdateCategoryOverrideRequest,
  UpdateDescriptionOverrideRequest,
  UpdateNameRequest,
} from '../models/TransactionApiTypes';

import type { GroupingCategoryRule } from '../models/GroupingCategoryRule';
import type { SaveGroupingCategoryRequest } from '../models/SaveGroupingCategoryRequest';

export interface ITransactionsApiClient {
  savePersonalTransferRule(id: number | undefined, request: SaveTransferRuleRequest, signal: AbortSignal): Promise<PersonalTransferRule>;
  deletePersonalTransferRule(ruleId: number, signal: AbortSignal): Promise<void>;
  getPersonalTransferRules(signal: AbortSignal): Promise<PersonalTransferRule[]>;
  getSystemTransferRules(signal: AbortSignal): Promise<SystemTransferRule[]>;
  getAccounts(signal: AbortSignal): Promise<TransactionAccount[]>;
  queryTransactions(queries: ProviderTransactionQuery[], signal: AbortSignal): Promise<TransactionQueryResult>;
  getProviderCategories(provider: string, signal: AbortSignal): Promise<ProviderCategory[]>;
  getOverrideHistory(provider: string, transactionId: number, signal: AbortSignal): Promise<TransactionOverrideHistoryEntry[]>;
  getOverrideRules(signal: AbortSignal): Promise<TransactionOverrideRule[]>;
  removeOverrideRule(provider: string, ruleId: number, signal: AbortSignal): Promise<void>;
  updateNameRule(provider: string, id: number, request: UpdateNameRuleRequest, signal: AbortSignal): Promise<void>;
  deleteNameRule(provider: string, id: number, signal: AbortSignal): Promise<void>;
  getNameRules(signal: AbortSignal): Promise<TransactionNameRule[]>;
  updateDescriptionOverride(provider: string, transactionId: number, request: UpdateDescriptionOverrideRequest, signal: AbortSignal): Promise<TransactionRecord>;
  removeDescriptionOverride(provider: string, transactionId: number, applyToMatchingTransactions: boolean, signal: AbortSignal): Promise<TransactionRecord>;
  updateName(provider: string, transactionId: number, request: UpdateNameRequest, signal: AbortSignal): Promise<void>;
  updateCategoryOverride(provider: string, transactionId: number, request: UpdateCategoryOverrideRequest, signal: AbortSignal): Promise<TransactionRecord>;
  removeCategoryOverride(provider: string, transactionId: number, applyToMatchingTransactions: boolean, signal: AbortSignal): Promise<TransactionRecord>;
  getSplit(provider: string, transactionId: number, signal: AbortSignal): Promise<TransactionRecord[]>;
  saveSplit(provider: string, transactionId: number, request: SaveSplitRequest, signal: AbortSignal): Promise<void>;
  updateSplitLine(provider: string, transactionId: number, request: SaveSplitChildRequest, signal: AbortSignal): Promise<TransactionRecord>;
  removeSplit(provider: string, transactionId: number, signal: AbortSignal): Promise<void>;
  getCategories(signal: AbortSignal): Promise<TransactionCategory[]>;
  createGroupingCategory(request: SaveGroupingCategoryRequest, signal: AbortSignal): Promise<TransactionCategory>;
  updateGroupingCategory(id: number, request: SaveGroupingCategoryRequest, signal: AbortSignal): Promise<TransactionCategory>;
  deleteGroupingCategory(id: number, signal: AbortSignal): Promise<void>;
  getGroupingCategoryRules(id: number, signal: AbortSignal): Promise<GroupingCategoryRule[]>;
  queryGroupingCategory(id: number, filter: TransactionFilter, signal: AbortSignal): Promise<TransactionQueryResult>;
  getCategoryOptions(signal: AbortSignal, provider?: string): Promise<TransactionCategoryRuleOptions[]>;
  getCategoryRuleOptions(signal: AbortSignal): Promise<TransactionCategoryRuleOptions[]>;
  getBankCategoryIcons(signal: AbortSignal): Promise<BankCategoryIcon[]>;
  saveBankCategoryIcon(category: string, icon: string | null, signal: AbortSignal): Promise<BankCategoryIcon>;
  getCustomCategories(signal: AbortSignal): Promise<CustomTransactionCategory[]>;
  createCustomCategory(name: string, signal: AbortSignal, icon?: string): Promise<CustomTransactionCategory>;
  renameCustomCategory(id: number, name: string, signal: AbortSignal, icon?: string): Promise<CustomTransactionCategory>;
  deleteCustomCategory(id: number, signal: AbortSignal): Promise<void>;
}
