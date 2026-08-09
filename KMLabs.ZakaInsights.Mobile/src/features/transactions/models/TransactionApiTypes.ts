export interface TransactionApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}

export type TransactionFlow = 'MoneyIn' | 'MoneyOut';

export interface TransactionRecord {
  provider: string;
  id: number;
  accountNumber: string;
  accountType?: string | null;
  date: string;
  description: string;
  originalDescription: string;
  descriptionOverride?: string | null;
  category: string;
  originalCategory: string;
  categoryOverride?: string | null;
  moneyIn?: number | null;
  moneyOut?: number | null;
  fee?: number | null;
  balance?: number | null;
  cardReference?: string | null;
  importSource?: string | null;
  parentTransactionId?: number | null;
  isSplitParent: boolean;
  isMatchedInternalTransfer: boolean;
  descriptionOverrideChangedAtUtc?: string | null;
  nameOverride?: string | null;
  categoryOverrideChangedAtUtc?: string | null;
}

export interface TransactionSummaryItem {
  label?: string;
  name?: string;
  total: number;
}

export interface TransactionSummary {
  name: string;
  total: number;
  items: TransactionSummaryItem[];
}

export interface TransactionQueryResult {
  transactions: TransactionRecord[];
  summaries: TransactionSummary[];
}

export interface TransactionAccount {
  provider: string;
  accountNumber: string;
  accountType: string;
  kind: string | number;
  name: string;
  currentBalance?: number | null;
  openingBalance?: number | null;
  availableBalance?: number | null;
  statementFromDate?: string | null;
  statementToDate?: string | null;
  statementMonths: string[];
  statementHistory: unknown[];
}

export interface TransactionSort {
  by: 'Date' | 'Description' | 'Category' | 'MoneyIn' | 'MoneyOut' | 'Fee' | 'Balance' | 'Amount' | 'Flow';
  direction: 'Ascending' | 'Descending';
}

export interface TransactionFilter {
  accountType?: string | null;
  accountNumbers?: string[] | null;
  fromDate?: string | null;
  toDate?: string | null;
  category?: string | null;
  description?: string | null;
  cardReference?: string | null;
  flow?: number | null;
  minimumAmount?: number | null;
  maximumAmount?: number | null;
  sort: TransactionSort;
}

export interface TransactionFilterState {
  provider?: string;
  accountNumbers: string[];
  month: string;
  category: string;
  description: string;
  flow?: TransactionFlow;
  minimumAmount: string;
  maximumAmount: string;
  sort: TransactionSort;
}

export interface ProviderTransactionQuery {
  provider: string;
  filter: TransactionFilter;
}

export interface MultiProviderTransactionQueryRequest {
  queries: ProviderTransactionQuery[];
}

export interface TransactionOverrideHistoryEntry {
  id: number;
  field: string;
  previousValue?: string | null;
  newValue?: string | null;
  changedAtUtc: string;
}

export interface TransactionOverrideRule {
  provider: string;
  id: number;
  description: string;
  category: string;
  overrideCategory: string;
  createdAtUtc: string;
}

export interface TransactionNameRule {
  provider: string;
  id: number;
  transactionId?: number | null;
  name: string;
  description: string;
  applyToFutureTransactions: boolean;
  createdAtUtc: string;
}

export interface ProviderCategory {
  id: number;
  name: string;
}

export interface TransactionCategory {
  id: number;
  name: string;
  icon: string;
  createdAtUtc: string;
  parentCategoryId?: number | null;
  parentCategoryName?: string | null;
  rules?: unknown[];
  components?: unknown[];
  parents?: unknown[];
  subcategories?: TransactionCategory[];
}

export interface CustomTransactionCategory {
  id: number;
  name: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface SplitChildInput {
  description: string;
  amount: string;
  category: string;
}

export interface SaveSplitRequest {
  children: Array<{
    description: string;
    amount: number;
    category: string;
  }>;
}

export interface UpdateDescriptionOverrideRequest {
  description: string;
  applyToMatchingTransactions: boolean;
}

export interface UpdateNameRequest {
  name: string;
  applyToFutureTransactions: boolean;
}

export interface UpdateCategoryOverrideRequest {
  category: string;
  applyToMatchingTransactions: boolean;
  applyToFutureTransactions: boolean;
}
