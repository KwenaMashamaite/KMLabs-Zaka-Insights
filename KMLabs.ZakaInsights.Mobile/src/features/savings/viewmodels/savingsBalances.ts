import type { SavingsAccount } from '../models/SavingsAccount';

export function savingsAccountKey(account: SavingsAccount): string {
  return JSON.stringify([account.provider, account.accountNumber]);
}

export function savingsAccountLabel(account: SavingsAccount): string {
  return account.displayName || account.accountName || account.accountType || 'Savings account';
}

export function savingsAccountDetail(account: SavingsAccount): string {
  return account.provider + ' · •••• ' + account.accountNumber.slice(-4);
}

export function savingsBalances(accounts: SavingsAccount[], selectedKey: string | null) {
  const selected = selectedKey === null ? accounts : accounts.filter((account) => savingsAccountKey(account) === selectedKey);
  const cents = selected.map((account) => Math.round(account.currentBalance * 100));
  const totalCents = cents.reduce((sum, amount) => sum + amount, 0);
  const hasShares = totalCents > 0 && cents.every((amount) => amount >= 0);

  return {
    selectionFound: selectedKey === null || selected.length > 0,
    total: totalCents / 100,
    accounts: selected.map((account, index) => ({
      account,
      key: savingsAccountKey(account),
      share: hasShares ? cents[index] / totalCents : null,
    })),
  };
}

/** Do not show a bank logo if a contribution cannot be linked to a single account. */
export function savingsProviderFor(accounts: SavingsAccount[], number: string, name: string): string | undefined {
  const normalize = (value: string) => value.trim().toLowerCase();
  if (!normalize(number)) return undefined;
  const numbers = accounts.filter((account) => normalize(account.accountNumber) === normalize(number));
  if (numbers.length === 1) return numbers[0].provider;
  const named = numbers.filter((account) => [account.accountName, account.displayName].some(
    (value) => normalize(name) !== '' && normalize(value) === normalize(name),
  ));
  return named.length === 1 ? named[0].provider : undefined;
}
