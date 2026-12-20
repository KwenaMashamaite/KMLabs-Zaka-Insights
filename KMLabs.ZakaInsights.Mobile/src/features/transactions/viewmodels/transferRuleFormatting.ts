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

const builtInRuleNames: Readonly<Record<string, string>> = {
  'capitec-account-transfer': 'Banking app transfers',
  'discovery-account-transfer': 'Transfers between accounts',
  'discovery-debit-order-transfer': 'Debit orders between accounts',
  'discovery-interest-cashback-adjustment': 'Interest cashback adjustments',
  'discovery-credit-card-overdue-payment': 'Overdue credit card payments',
};

export const builtInTransferGuidance = 'These rules are read-only. Choose which ones to use in Transfer settings.';

export function builtInTransferName(rule: { key: string; name: string }) {
  return Object.hasOwn(builtInRuleNames, rule.key) ? builtInRuleNames[rule.key] : rule.name;
}

export function transferRuleMatchesSearch(rule: PersonalTransferRule, query: string) {
  const value = query.trim().toLowerCase();
  return !value || [
    rule.name, rule.sourceProvider, rule.destinationProvider, rule.sourceAccountNumber.slice(-4),
    rule.destinationAccountNumber.slice(-4), transferRuleScope(rule), transferRuleType(rule.type),
  ].some((part) => part.toLowerCase().includes(value));
}

export function transferStatementPattern(value: string) {
  return value.replace(/^Money (?:out|in):\s*/i, '')
    .replace(/^(Banking App Transfer (?:To|Received From)) … : Transfer …$/, '$1 [account] : Transfer [reference]');
}

export function transferMatchRequirements(value: string) {
  const common = /^Same date and amount, different accounts, with (.+)\.$/.exec(value);
  if (!common) return value ? [value] : [];
  return ['Both transactions have the same date and amount.', 'The accounts are different.',
    common[1].charAt(0).toUpperCase() + common[1].slice(1) + '.'];
}
