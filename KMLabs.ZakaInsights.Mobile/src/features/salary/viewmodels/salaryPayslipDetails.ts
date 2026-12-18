import type { PaySlip } from '../models/PaySlip';
import type { SalaryBreakdownBasis } from '../models/SalaryBreakdownBasis';
import type { SalaryLineItemView } from '../models/SalaryLineItemView';

export function exactPayslip(rows: PaySlip[], selected: Pick<PaySlip, 'id' | 'provider' | 'salaryMonth'>): PaySlip | null {
  return rows.find((row) => row.id === selected.id && row.provider === selected.provider &&
    row.salaryMonth.slice(0, 7) === selected.salaryMonth.slice(0, 7)) ?? null;
}

export function payslipBonus(paySlip: PaySlip): number {
  return paySlip.earnings.filter((item) => `${item.name} ${item.description ?? ''}`.toLowerCase().includes('bonus'))
    .reduce((sum, item) => sum + item.amount, 0);
}

export function payslipLines(paySlip: PaySlip, view: SalaryLineItemView) {
  return view === 'earnings' ? paySlip.earnings : view === 'deductions' ? paySlip.deductions : paySlip.costToCompanyItems;
}

export function payslipBreakdown(paySlip: PaySlip, basis: SalaryBreakdownBasis) {
  if (basis === 'gross') {
    return { total: paySlip.grossPay, entries: [
      { name: 'Employee deductions', amount: Math.max(0, paySlip.totalDeductions) },
      { name: 'Nett pay', amount: Math.max(0, paySlip.nettPay) },
    ].filter(({ amount }) => amount > 0) };
  }
  const ctc = Math.max(0, paySlip.costToCompany);
  const employer = Math.min(ctc, Math.max(0, paySlip.costToCompanyItems.reduce((sum, item) => sum + item.amount, 0)));
  return { total: paySlip.costToCompany, entries: [
    { name: 'Employer contributions', amount: employer },
    { name: 'Salary package', amount: ctc - employer },
  ].filter(({ amount }) => amount > 0) };
}

export function presentPayslipBreakdown(paySlip: PaySlip, basis: SalaryBreakdownBasis) {
  const { total, entries } = payslipBreakdown(paySlip, basis);
  const parts = entries.reduce((sum, item) => sum + item.amount, 0);
  const primaryName = basis === 'ctc' ? 'Salary package' : 'Nett pay';
  return {
    mismatched: Math.abs(parts - total) >= 0.01,
    entries: [...entries].sort((a, b) => Number(b.name === primaryName) - Number(a.name === primaryName)).map((item) => ({
      ...item,
      name: item.name === 'Nett pay' ? 'Take-home pay' : item.name === 'Employee deductions' ? 'Total deductions' : item.name,
      primary: item.name === primaryName,
      barShare: item.amount / parts,
      totalShare: total > 0 ? item.amount / total : null,
    })),
  };
}

export function hasPayslipDocument(paySlip: Pick<PaySlip, 'documentId'>): boolean {
  return paySlip.documentId !== null && Number.isSafeInteger(paySlip.documentId) && paySlip.documentId > 0;
}

export type AnnualSalaryMetric = 'ctc' | 'bonus' | 'gross' | 'deductions' | 'nett';

export interface AnnualSalaryRow {
  year: string;
  months: number;
  ctc: number;
  bonus: number;
  gross: number;
  deductions: number;
  nett: number;
}

export function annualSalaryRows(paySlips: PaySlip[], provider: string): AnnualSalaryRow[] {
  const byYear = new Map<string, { months: Set<string>; row: AnnualSalaryRow }>();
  for (const slip of paySlips) {
    if (provider !== 'All' && slip.provider.toLowerCase() !== provider.toLowerCase()) continue;
    const month = /^(\d{4})-(0[1-9]|1[0-2])/.exec(slip.salaryMonth);
    if (!month) continue;
    const year = month[1];
    const entry = byYear.get(year) ?? { months: new Set<string>(), row: { year, months: 0, ctc: 0, bonus: 0, gross: 0, deductions: 0, nett: 0 } };
    entry.months.add(month[2]);
    entry.row.ctc += slip.costToCompany;
    entry.row.bonus += payslipBonus(slip);
    entry.row.gross += slip.grossPay;
    entry.row.deductions += slip.totalDeductions;
    entry.row.nett += slip.nettPay;
    byYear.set(year, entry);
  }
  return [...byYear.values()].map(({ row, months }) => ({ ...row, months: months.size })).sort((a, b) => a.year.localeCompare(b.year));
}
