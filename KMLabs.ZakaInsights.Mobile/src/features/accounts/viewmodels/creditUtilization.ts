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

export function latestCombinedCreditSnapshot(value: import('../models/CreditUtilization').CreditUtilization) {
  const latest = value.points.reduce<(typeof value.points)[number] | undefined>((current, point) => {
    const day = point.date.slice(0, 10);
    const date = new Date(day + 'T00:00:00Z');
    return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === day
      && (!current || point.date > current.date) ? point : current;
  }, undefined);
  if (!latest) return undefined;
  const percent = creditUsage(latest.utilizedAmount, latest.creditLimit);
  if (percent === undefined || percent < 0 || !Number.isFinite(percent)) return undefined;
  return { date: latest.date.slice(0, 10), used: latest.utilizedAmount, limit: latest.creditLimit, percent,
    progress: Math.min(percent, 100) };
}
