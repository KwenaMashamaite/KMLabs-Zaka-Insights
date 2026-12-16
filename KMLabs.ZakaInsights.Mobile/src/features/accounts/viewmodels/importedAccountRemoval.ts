import type { AccountIdentity } from '../models/AccountIdentity';

export function importedAccountPath(account: AccountIdentity): string | undefined {
  if (!account.provider.trim() || !account.accountNumber.trim()) return;
  return '/api/financial-data/providers/' + encodeURIComponent(account.provider) + '/accounts/' + encodeURIComponent(account.accountNumber);
}

export function confirmedImportedRemoval(body: string): boolean {
  try { return JSON.parse(body.replace(/^\uFEFF/, ''))?.success === true; } catch { return false; }
}


export function importedStatementRemovalPath(account: AccountIdentity, month: string): string | undefined {
  const base = importedAccountPath(account);
  const parts = /^(\d{4})-(0[1-9]|1[0-2])$/.exec(month);
  if (!base || !parts || Number(parts[1]) < 1) return;
  return base + '/statements/' + Number(parts[1]) + '/' + Number(parts[2]);
}
