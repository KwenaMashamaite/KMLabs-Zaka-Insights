import type { LoanCreditOverview } from '../models/LoanCreditOverview';

export function creditHealthBand(percent: number) {
  if (!Number.isFinite(percent)) return undefined;
  return percent < 30 ? 'Healthy' : percent <= 50 ? 'Moderate' : 'High';
}

export function readLoanCreditOverview(value: unknown): LoanCreditOverview {
  const x = value as LoanCreditOverview | null;
  if (!x || ![x.combinedCreditLimit, x.totalOwed, x.availableCredit, x.overallUtilizationPercent].every(Number.isFinite)
    || !Array.isArray(x.creditCards) || x.creditCards.some((card) => !card
      || ![card.provider, card.providerName, card.accountName, card.maskedAccountNumber, card.dataThrough].every((field) => typeof field === 'string')
      || !Number.isFinite(Date.parse(card.dataThrough))
      || ![card.creditLimit, card.amountOwed, card.availableCredit, card.utilizationPercent].every(Number.isFinite))) {
    throw new Error('Credit-card positions were not returned.');
  }
  return x;
}

export function visibleCardSuffix(masked: string): string {
  const suffix = masked.match(/\d{4}$/)?.[0];
  return suffix ? '•••• ' + suffix : '••••';
}
