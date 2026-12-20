import type { TransactionAccount } from '../../transactions/models/TransactionAccount';

export function portfolioProviderLabel(value: string): string {
  const provider = value.toLowerCase();
  if (provider === 'capitec' || provider === 'capitec bank') return 'Capitec Bank';
  if (provider === 'discovery' || provider === 'discovery bank') return 'Discovery Bank';
  return value;
}

export function portfolioKindLabel(value: TransactionAccount['kind']): string {
  const normalized = String(value).toLowerCase();
  if (normalized === '1' || normalized === 'transactional') return 'Transactional';
  if (normalized === '2' || normalized === 'credit') return 'Credit';
  if (normalized === '3' || normalized === 'savings') return 'Savings';
  return 'Other accounts';
}

export function maskedPortfolioNumber(value: string): string {
  return value.length >= 4 ? '•••• ' + value.slice(-4) : '••••';
}

export function filteredPortfolio(accounts: TransactionAccount[], provider: string | null, kind: string | null, search: string) {
  const query = search.toLowerCase().trim();
  const groups = new Map<string, TransactionAccount[]>();
  for (const account of accounts) {
    const label = portfolioKindLabel(account.kind);
    if (provider !== null && account.provider.toLowerCase() !== provider.toLowerCase()) continue;
    if (kind !== null && kind !== label) continue;
    if (query && ![account.name, account.accountType, portfolioProviderLabel(account.provider), label, account.accountNumber.slice(-4)]
      .some((value) => value?.toLowerCase().includes(query))) continue;
    const group = groups.get(label) ?? [];
    group.push(account);
    groups.set(label, group);
  }
  const order = ['Transactional', 'Savings', 'Credit', 'Other accounts'];
  return [...groups.entries()].sort(([left], [right]) => order.indexOf(left) - order.indexOf(right)).map(([label, rows]) => ({
    label, accounts: rows.sort((left, right) => portfolioProviderLabel(left.provider).localeCompare(portfolioProviderLabel(right.provider))
      || left.name.localeCompare(right.name) || left.accountNumber.localeCompare(right.accountNumber)),
  }));
}

export function accountBalanceFields(account: TransactionAccount) {
  const fields = [{ label: 'Current balance', value: account.currentBalance }, { label: 'Available balance', value: account.availableBalance }];
  return fields.filter((field): field is { label: string; value: number } => typeof field.value === 'number' && Number.isFinite(field.value));
}

export function sameAccount(left: import('../models/AccountIdentity').AccountIdentity, right: import('../models/AccountIdentity').AccountIdentity): boolean {
  return left.provider.toLowerCase() === right.provider.toLowerCase()
    && left.accountNumber.toLowerCase() === right.accountNumber.toLowerCase();
}

/** Groups visible picker choices by bank, then account type, omitting empty headings. */
export function groupAccountsByBankAndType(accounts: readonly TransactionAccount[], search: string) {
  const query = search.trim().toLowerCase();
  const groups = new Map<string, Map<string, TransactionAccount[]>>();
  for (const account of accounts) {
    const bank = portfolioProviderLabel(account.provider);
    const kind = portfolioKindLabel(account.kind);
    const section = kind === 'Transactional' ? 'Transaction' : kind;
    if (query && ![bank, section, account.name, account.accountType, account.accountNumber.slice(-4)]
      .filter(Boolean).join(' ').toLowerCase().includes(query)) continue;
    const sections = groups.get(bank) ?? new Map<string, TransactionAccount[]>();
    const rows = sections.get(section) ?? [];
    rows.push(account);
    sections.set(section, rows);
    groups.set(bank, sections);
  }
  return [...groups.entries()].sort(([left], [right]) => left.localeCompare(right)).map(([bank, sections]) => ({
    bank,
    sections: ['Transaction', 'Credit', 'Savings', 'Other accounts'].flatMap((title) => {
      const rows = sections.get(title);
      return rows?.length ? [{ title, rows }] : [];
    }),
  }));
}
