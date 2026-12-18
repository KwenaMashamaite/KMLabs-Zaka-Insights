import type { PaySlip } from '../models/PaySlip';

export const allSalaryProviders = 'All';

export function formatSalaryMonth(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
}

export function formatCurrency(value: number): string {
  return `R${value.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

export function payslipProviders(paySlips: PaySlip[]): string[] {
  const providers = new Map<string, string>();
  for (const { provider } of paySlips) {
    if (provider.trim() && !providers.has(provider.toLowerCase())) providers.set(provider.toLowerCase(), provider);
  }
  return [allSalaryProviders, ...[...providers.values()].sort((a, b) => a.localeCompare(b))];
}

export function filterPaySlips(paySlips: PaySlip[], provider: string, search: string): PaySlip[] {
  const query = search.trim().toLowerCase();
  return paySlips.filter((item) => (provider === allSalaryProviders || item.provider.toLowerCase() === provider.toLowerCase()) &&
    (!query || [
      item.provider, formatSalaryMonth(item.salaryMonth), item.salaryMonth.slice(0, 7),
      ...[...item.costToCompanyItems, ...item.earnings, ...item.deductions].flatMap((line) => [line.name, line.description ?? '']),
    ].some((value) => value.toLowerCase().includes(query))))
    .sort((left, right) => new Date(right.salaryMonth).getTime() - new Date(left.salaryMonth).getTime());
}

const monthPattern = /^(\d{4})-(0[1-9]|1[0-2])(?=-|$)/;

export function payslipMonth(value: string) {
  const parts = monthPattern.exec(value);
  if (!parts) return undefined;
  const [, year, number] = parts;
  const name = new Date(`${year}-${number}-01T00:00:00Z`).toLocaleDateString('en-ZA', { month: 'long', timeZone: 'UTC' });
  return { year, number, name };
}

export function groupPayslipsByYear(paySlips: readonly PaySlip[]) {
  const groups = new Map<string | undefined, { entries: PaySlip[]; months: Set<string> }>();
  for (const paySlip of paySlips) {
    const [, year, month] = monthPattern.exec(paySlip.salaryMonth) ?? [];
    const group = groups.get(year) ?? { entries: [], months: new Set<string>() };
    group.entries.push(paySlip);
    if (month) group.months.add(month);
    groups.set(year, group);
  }
  return [...groups].sort(([left], [right]) => (right ?? '').localeCompare(left ?? ''))
    .map(([year, { entries, months }]) => ({ year, entries, monthCount: months.size }));
}
