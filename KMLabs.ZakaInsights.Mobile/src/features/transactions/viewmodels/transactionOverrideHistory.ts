import type { TransactionOverrideHistoryEntry, TransactionRecord } from '../models/TransactionApiTypes';
import type { ITransactionsApiClient } from '../services/ITransactionsApiClient';

export function overrideHistoryKey(provider: string, transactionId: number): string {
  return JSON.stringify([provider, transactionId]);
}

export async function loadOverrideHistory(
  client: Pick<ITransactionsApiClient, 'getOverrideHistory'>,
  provider: string,
  transactionId: number,
  signal: AbortSignal,
): Promise<TransactionOverrideHistoryEntry[]> {
  const entries = await client.getOverrideHistory(provider, transactionId, signal);
  if (!Array.isArray(entries) || entries.some((entry) => !entry
    || !Number.isFinite(entry.id) || typeof entry.field !== 'string' || typeof entry.changedAtUtc !== 'string'
    || (entry.previousValue != null && typeof entry.previousValue !== 'string')
    || (entry.newValue != null && typeof entry.newValue !== 'string'))) {
    throw new Error('The override history response is incomplete.');
  }
  // The API orders changes newest first, with its immutable entry ID as the tie-breaker.
  return entries;
}

export function describeOverrideHistory(
  entry: TransactionOverrideHistoryEntry,
  record: Pick<TransactionRecord, 'originalDescription' | 'originalCategory'>,
) {
  const field = entry.field.trim().toLowerCase();
  const label = field === 'description' ? 'Description' : field === 'category' ? 'Category' : 'Override';
  const imported = (field === 'description' ? record.originalDescription
    : field === 'category' ? record.originalCategory : undefined) || 'Original value';
  return {
    label: `${label} ${entry.newValue == null ? 'reverted' : 'changed'}`,
    previous: entry.previousValue ?? imported,
    next: entry.newValue ?? imported,
  };
}

const dateTimeFormat = new Intl.DateTimeFormat('en-ZA', {
  day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
});

export function formatOverrideHistoryDate(value: string): string {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? 'Date unavailable' : dateTimeFormat.format(date);
}

const calendarDateFormat = new Intl.DateTimeFormat('en-ZA', {
  day: '2-digit', month: 'short', year: 'numeric',
});
const timeFormat = new Intl.DateTimeFormat('en-ZA', {
  hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
});

export function formatOverrideHistoryTime(value: string): string {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? 'Time unavailable' : timeFormat.format(date);
}

export function formatOverrideHistoryTimestamp(value: string, transactionDate: string, now = new Date()): string {
  const changed = new Date(value);
  if (Number.isNaN(changed.getTime())) return 'Date unavailable';

  const today = calendarDateFormat.format(now);
  // Bank dates represent a calendar day; override timestamps represent an instant.
  const transactionDay = new Date(transactionDate.slice(0, 10) + 'T12:00:00');
  const changedDay = calendarDateFormat.format(changed);
  return !Number.isNaN(transactionDay.getTime()) && calendarDateFormat.format(transactionDay) === today && changedDay === today
    ? timeFormat.format(changed)
    : changedDay;
}

export function groupOverrideHistory(entries: readonly TransactionOverrideHistoryEntry[]) {
  const groups: { day: string; entries: TransactionOverrideHistoryEntry[] }[] = [];
  for (const entry of entries) {
    const date = new Date(entry.changedAtUtc);
    const day = Number.isNaN(date.getTime()) ? 'Date unavailable' : calendarDateFormat.format(date);
    const current = groups[groups.length - 1];
    if (current?.day === day) {
      current.entries.push(entry);
    } else {
      groups.push({ day, entries: [entry] });
    }
  }
  return groups;
}
