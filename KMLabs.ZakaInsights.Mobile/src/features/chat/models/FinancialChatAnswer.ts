export interface FinancialTransactionReference {
  provider: 'Capitec' | 'Discovery';
  transactionId: number;
  date: string;
}

export type FinancialDestination =
  | { page: 'transactions'; references: FinancialTransactionReference[] }
  | { page: 'budgets' | 'savings' | 'accounts' | 'loans' | 'reports' };

export interface FinancialChatAnswer {
  summary: string;
  metrics?: { value: string; label: string; context?: string; tone?: number | string }[];
  table?: { title?: string; columns: string[]; rows: { values: string[] }[] } | null;
  highlights?: { title: string; detail: string; tone?: number | string }[];
  details?: string[];
  sources?: { title: string; publisher?: string; publishedDate?: string | null; url?: string }[];
  writeDestinations?: unknown;
  relatedPage?: { label?: string; page: unknown; transactionReferences?: unknown } | null;
}

export interface FinancialChatRecordDestination {
  kind: 1 | 2 | 3 | 4 | 5;
  recordId: number;
  parentId?: number | null;
  period?: string | null;
  provider?: 'Capitec' | 'Discovery';
}
