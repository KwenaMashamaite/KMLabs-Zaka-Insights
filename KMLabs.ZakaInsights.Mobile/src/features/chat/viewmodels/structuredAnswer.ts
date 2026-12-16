import type { FinancialDestination, FinancialTransactionReference } from '../models/FinancialChatAnswer';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';
import type { ProviderTransactionQuery } from '../../transactions/models/ProviderTransactionQuery';

const pages = ['transactions', 'budgets', 'savings', 'accounts', 'loans', 'reports'] as const;
const dateKey = (input: unknown) => {
  if (typeof input !== 'string' || !/^\d{4}-\d{2}-\d{2}(?:$|T)/.test(input)) return undefined;
  const date = input.slice(0, 10);
  const time = new Date(date + 'T00:00:00Z');
  return Number.isFinite(time.getTime()) && time.toISOString().startsWith(date) ? date : undefined;
};
const providerKey = (value: unknown) => typeof value === 'string' && value.toLowerCase() === 'capitec' ? 'Capitec'
  : typeof value === 'string' && value.toLowerCase() === 'discovery' ? 'Discovery' : undefined;

export function chatDestination(page: unknown, references: unknown): FinancialDestination | undefined {
  const name = typeof page === 'number' ? pages[page] : pages.find((choice) => typeof page === 'string' && page.toLowerCase() === choice);
  if (!name) return undefined;
  if (name !== 'transactions') return { page: name };
  if (!Array.isArray(references) || references.length === 0 || references.length > 100) return undefined;
  const exact = new Map<string, FinancialTransactionReference>();
  for (const item of references) {
    const provider = providerKey(item?.provider), date = dateKey(item?.date), transactionId = item?.transactionId;
    if (!provider || !date || !Number.isSafeInteger(transactionId) || transactionId < 1) return undefined;
    exact.set(provider + '/' + transactionId + '/' + date, { provider, transactionId, date });
  }
  return { page: 'transactions', references: [...exact.values()] };
}

export function referencedQueries(items: FinancialTransactionReference[]): ProviderTransactionQuery[] {
  const scopes = new Map<string, ProviderTransactionQuery>();
  for (const { provider, date } of items) {
    scopes.set(provider + date, { provider, filter: { fromDate: date, toDate: date, sort: { sortBy: 1, direction: 2 } } });
  }
  return [...scopes.values()];
}

export function exactChatTransactions(items: FinancialTransactionReference[], records: TransactionRecord[]) {
  return items.flatMap(({ provider, transactionId, date }) => {
    const matches = records.filter((row) => providerKey(row.provider) === provider && row.id === transactionId && dateKey(row.date) === date);
    return matches.length === 1 ? matches : [];
  });
}

export function tableRows(columns: unknown, rows: unknown) {
  if (!Array.isArray(columns) || columns.length < 2 || columns.length > 5 || columns.some((value) => typeof value !== 'string')) return [];
  return Array.isArray(rows) ? rows
    .filter((item) => Array.isArray(item?.values) && item.values.length === columns.length && item.values.every((cell: unknown) => typeof cell === 'string'))
    .slice(0, 8).map((item) => item.values as string[]) : [];
}

/** Accepts only the server's closed set of exact record identifiers, never navigation URLs. */
export function financialWriteDestinations(value: unknown): import('../models/FinancialChatAnswer').FinancialChatRecordDestination[] {
  if (!Array.isArray(value)) return [];
  return value.flatMap(raw => {
    if (raw == null || typeof raw !== 'object' || !Number.isSafeInteger(raw.recordId) || raw.recordId <= 0 ||
      ![1, 2, 3, 4, 5].includes(raw.kind)) return [];
    const withPeriod = raw.kind <= 3;
    if (withPeriod) {
      if (typeof raw.period !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(raw.period)) return [];
      const date = new Date(raw.period + 'T00:00:00Z');
      if (!Number.isFinite(date.getTime()) || date.toISOString().slice(0, 10) !== raw.period) return [];
    } else if (raw.period != null) return [];
    const withParent = raw.kind === 2 || raw.kind === 5;
    if (withParent ? (!Number.isSafeInteger(raw.parentId) || raw.parentId <= 0) : raw.parentId != null) return [];
    if (raw.kind === 3 ? raw.provider !== 'Capitec' && raw.provider !== 'Discovery' : raw.provider != null) return [];
    return [{ kind: raw.kind as 1 | 2 | 3 | 4 | 5, recordId: raw.recordId as number,
      ...(raw.kind === 3 ? { provider: raw.provider as 'Capitec' | 'Discovery' } : {}),
      parentId: raw.parentId as number | null | undefined,
      period: raw.period as string | null | undefined }];
  }).filter((entry, index, all) => all.findIndex(other => other.kind === entry.kind && other.parentId === entry.parentId &&
    other.recordId === entry.recordId && other.period === entry.period && other.provider === entry.provider) === index).slice(0, 12);
}
