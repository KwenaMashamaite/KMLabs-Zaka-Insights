import type { AccountIdentity } from '../models/AccountIdentity';

export function importedAccountPath(account: AccountIdentity): string | undefined {
  if (!account.provider.trim() || !account.accountNumber.trim()) return;
  return '/api/financial-data/providers/' + encodeURIComponent(account.provider) + '/accounts/' + encodeURIComponent(account.accountNumber);
}

export function confirmedImportedRemoval(body: string): boolean {
  try { return JSON.parse(body.replace(/^\uFEFF/, ''))?.success === true; } catch { return false; }
}
