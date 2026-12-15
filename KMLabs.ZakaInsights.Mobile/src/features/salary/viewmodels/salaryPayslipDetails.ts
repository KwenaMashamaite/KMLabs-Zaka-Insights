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

export function hasPayslipDocument(paySlip: Pick<PaySlip, 'documentId'>): boolean {
  return paySlip.documentId !== null && Number.isSafeInteger(paySlip.documentId) && paySlip.documentId > 0;
}
