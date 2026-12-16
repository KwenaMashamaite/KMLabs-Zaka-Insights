import type { TransactionAccount } from '../../transactions/models/TransactionAccount';

export type CreditAccountIdentity = Pick<TransactionAccount, 'provider' | 'accountNumber' | 'kind'>;

export function isEligibleCreditAccount(account: CreditAccountIdentity): boolean {
  return !!account.accountNumber && ['capitec', 'discovery'].includes(account.provider.toLowerCase())
    && ['2', 'credit'].includes(String(account.kind).toLowerCase());
}

export function creditTarget(input: string): number | undefined {
  const cleaned = input.trim().replace(',', '.');
  if (!/^\d+(?:\.\d+)?$/.test(cleaned)) return undefined;
  const value = Number(cleaned);
  return value > 0 && value <= 100 ? value : undefined;
}

export function creditUsage(utilized: number, limit: number) {
  return Number.isFinite(utilized) && Number.isFinite(limit) && limit > 0 ? utilized / limit * 100 : undefined;
}
