import type { LoanOverview } from '../models/LoanOverview';

export function readLoanOverview(value: unknown): LoanOverview {
  const data = value as Partial<LoanOverview> | null;
  if (!data || typeof data.totalDebt !== 'number' || !Number.isFinite(data.totalDebt) || data.totalDebt < 0
    || !Array.isArray(data.categories) || data.categories.some((row) => !row || typeof row.category !== 'string'
      || typeof row.displayName !== 'string' || !Number.isFinite(row.amountOwed) || row.amountOwed < 0
      || !Number.isFinite(row.percentage) || row.percentage < 0 || row.percentage > 100)) {
    throw new Error('Loan overview was not returned.');
  }
  return { totalDebt: data.totalDebt, categories: data.categories };
}
