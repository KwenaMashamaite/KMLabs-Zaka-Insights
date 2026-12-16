import type { SavingsAccount } from '../models/SavingsAccount';
import type { SavingsContribution } from '../models/SavingsContribution';
import type { SavingsContributionPeriod } from '../models/SavingsContributionPeriod';

export const contributionPeriods: { key: SavingsContributionPeriod; label: string }[] = [
  { key: '3months', label: 'Last 3 months' }, { key: '6months', label: 'Last 6 months' },
  { key: '12months', label: 'Last 12 months' }, { key: 'all', label: 'All time' }, { key: 'custom', label: 'Custom date range' },
];

function dateKey(date: Date) {
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-');
}

export function contributionDates(period: SavingsContributionPeriod, custom: { from: string; to: string }, today = new Date()) {
  if (period === 'custom') return custom;
  const months = period === '3months' ? 3 : period === '6months' ? 6 : 12;
  return { from: period === 'all' ? '' : dateKey(new Date(today.getFullYear(), today.getMonth() - months + 1, 1)), to: dateKey(today) };
}

export function validContributionRange(from: string, to: string): boolean {
  const valid = (value: string) => /^\d{4}-\d{2}-\d{2}$/.test(value)
    && Number.isFinite(Date.parse(value)) && new Date(value).toISOString().slice(0, 10) === value;
  return valid(from) && valid(to) && from <= to;
}

export function contributionHistory(contributions: SavingsContribution[], accounts: SavingsAccount[], selected: SavingsAccount | null,
  scope: { from: string; to: string }) {
  const normalize = (value: string) => value.trim().toLowerCase();
  const rows = contributions.filter((row) => {
    const day = row.date.slice(0, 10);
    if (day < scope.from || day > scope.to) return false;
    if (!selected) return true;
    if (normalize(row.accountNumber) !== normalize(selected.accountNumber)) return false;
    const sameNumber = accounts.filter((account) => normalize(account.accountNumber) === normalize(selected.accountNumber));
    if (sameNumber.length === 1) return sameNumber[0] === selected;
    const accountName = normalize(row.accountName);
    const matching = sameNumber.filter((account) => [account.accountName, account.displayName]
      .some((name) => accountName !== '' && normalize(name) === accountName));
    return matching.length === 1 && matching[0] === selected;
  }).sort((a, b) => b.date.localeCompare(a.date));
  const totals = new Map<string, number>();
  let sum = 0;
  for (const row of rows) {
    const key = row.date.slice(0, 7);
    const amount = Math.round(row.amount * 100);
    totals.set(key, (totals.get(key) ?? 0) + amount);
    sum += amount;
  }
  const months: { month: string; amount: number }[] = [];
  if (rows.length) {
    const first = (scope.from || rows[rows.length - 1].date).slice(0, 7);
    const last = scope.to.slice(0, 7);
    const monthIndex = (key: string) => Number(key.slice(0, 4)) * 12 + Number(key.slice(5, 7)) - 1;
    if (/^\d{4}-(0[1-9]|1[0-2])$/.test(first) && /^\d{4}-(0[1-9]|1[0-2])$/.test(last)) {
      for (let index = monthIndex(first); index <= monthIndex(last); index++) {
        const month = String(Math.floor(index / 12)).padStart(4, '0') + '-' + String(index % 12 + 1).padStart(2, '0');
        months.push({ month, amount: (totals.get(month) ?? 0) / 100 });
      }
    }
  }
  return { rows, total: sum / 100, months };
}
