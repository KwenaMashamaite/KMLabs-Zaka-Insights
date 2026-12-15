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
