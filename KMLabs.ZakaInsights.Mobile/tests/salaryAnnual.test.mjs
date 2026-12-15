import assert from 'node:assert/strict';
import test from 'node:test';
import { annualSalaryRows } from '../src/features/salary/viewmodels/salaryPayslipDetails.ts';

const slip = { provider: 'Sage', salaryMonth: '2025-12-01T00:00:00Z', costToCompany: 200, grossPay: 160,
  nettPay: 140, totalDeductions: 20, earnings: [{ name: 'Bonus', amount: 20 }] };
test('annual totals group actual imported calendar months without extrapolation', () => {
  const rows = annualSalaryRows([slip, { ...slip, salaryMonth: '2026-01-01' }, { ...slip, provider: 'Other' }], 'All');
  assert.deepEqual(rows, [
    { year: '2025', months: 1, ctc: 400, bonus: 40, gross: 320, deductions: 40, nett: 280 },
    { year: '2026', months: 1, ctc: 200, bonus: 20, gross: 160, deductions: 20, nett: 140 },
  ]);
});
test('provider selection and absence of imports never fabricate annual rows', () => {
  assert.equal(annualSalaryRows([slip, { ...slip, provider: 'Other' }], 'sage')[0].nett, 140);
  assert.deepEqual(annualSalaryRows([slip], 'Unknown'), []);
  assert.deepEqual(annualSalaryRows([], 'All'), []);
});
