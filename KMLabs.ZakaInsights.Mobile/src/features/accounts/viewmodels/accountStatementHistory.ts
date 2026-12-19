import type { AccountIdentity } from '../models/AccountIdentity';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';

export interface AccountStatementMonth {
  month: string;
  uploadedAtUtc?: string;
  documentId?: number;
}

export function importedMonth(input: unknown): string | undefined {
  return typeof input === 'string' && /^\d{4}-(0[1-9]|1[0-2])(?:$|-)/.test(input) ? input.slice(0, 7) : undefined;
}

export function accountStatementHistory(account: Pick<TransactionAccount, 'statementHistory' | 'statementMonths'>) {
  const result = new Map<string, AccountStatementMonth>();
  const repeat = new Set<string>();
  const history = Array.isArray(account.statementHistory) ? account.statementHistory : [];
  for (const raw of history) {
    const entry = raw as { month?: unknown; uploadedAtUtc?: unknown; documentId?: unknown } | null;
    const month = importedMonth(entry?.month);
    if (!month) continue;
    if (result.has(month)) repeat.add(month);
    result.set(month, {
      month,
      uploadedAtUtc: typeof entry?.uploadedAtUtc === 'string' && Number.isFinite(Date.parse(entry.uploadedAtUtc)) ? entry.uploadedAtUtc : undefined,
      documentId: typeof entry?.documentId === 'number' && Number.isInteger(entry.documentId) && entry.documentId > 0 ? entry.documentId : undefined,
    });
  }
  if (Array.isArray(account.statementMonths)) for (const stamp of account.statementMonths) {
    const month = importedMonth(stamp);
    if (month && !result.has(month)) result.set(month, { month });
  }
  return [...result.values()].map((entry) => repeat.has(entry.month) ? { month: entry.month } : entry)
    .sort((a, b) => b.month.localeCompare(a.month));
}

export function statementLedgerScope(account: AccountIdentity, month: string, defaults: TransactionFilterState): TransactionFilterState | undefined {
  if (importedMonth(month) !== month || !account.provider.trim() || !account.accountNumber.trim()) return;
  const [year, mm] = month.split('-').map(Number);
  return { ...defaults, providers: [account.provider], accountNumbers: [account.accountNumber], accountSelections: [account],
    month, fromDate: month + '-01', toDate: new Date(Date.UTC(year, mm, 0, 12)).toISOString().slice(0, 10) };
}

export function groupAccountStatements(statements: readonly AccountStatementMonth[]) {
  const byYear = new Map<string, AccountStatementMonth[]>();
  for (const row of [...statements].sort((a, b) => b.month.localeCompare(a.month))) {
    const year = row.month.slice(0, 4);
    const rows = byYear.get(year) ?? [];
    rows.push(row);
    byYear.set(year, rows);
  }
  return [...byYear].map(([year, rows]) => ({ year, rows }));
}
