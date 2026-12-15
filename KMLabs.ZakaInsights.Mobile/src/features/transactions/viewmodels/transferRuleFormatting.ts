import type { PersonalTransferRule } from '../models/PersonalTransferRule';

export function transferRuleType(value: number | string): string {
  const type = String(value).toLowerCase();
  if (type === '0' || type === 'interaccount') return 'Between accounts';
  if (type === '1' || type === 'crossbank') return 'Between banks';
  return 'Transfer';
}

export function transferRuleScope(rule: Pick<PersonalTransferRule, 'applyToExistingTransactions' | 'applyToFutureTransactions'>) {
  if (rule.applyToExistingTransactions && rule.applyToFutureTransactions) return 'Existing and future transactions';
  if (rule.applyToExistingTransactions) return 'Existing transactions';
  if (rule.applyToFutureTransactions) return 'Future transactions';
  return 'No application scope';
}

export function transferRuleAccount(account: string | null | undefined): string {
  return account?.trim() ? `Account ending ${account.trim().slice(-4)}` : 'Any account';
}
