import assert from 'node:assert/strict';
import test from 'node:test';
import { exactPayslip, hasPayslipDocument, payslipBonus, payslipBreakdown, payslipLines } from '../src/features/salary/viewmodels/salaryPayslipDetails.ts';

const slip = {
  id: 3, provider: 'Sage', salaryMonth: '2026-12-01T00:00:00Z', documentId: 8,
  costToCompany: 3100, grossPay: 2800, nettPay: 2300, totalDeductions: 475,
  costToCompanyItems: [{ name: 'Employer pension', amount: 300 }],
  earnings: [{ name: 'Basic pay', amount: 2600 }, { name: 'Performance bonus', amount: 200 }],
  deductions: [{ name: 'PAYE', amount: 460 }, { name: 'UIF', amount: 15 }],
};

test('breakdown preserves imported gross and CTC totals and actual known portions', () => {
  assert.deepEqual(payslipBreakdown(slip, 'ctc'), { total: 3100, entries: [
    { name: 'Employer contributions', amount: 300 }, { name: 'Salary package', amount: 2800 },
  ] });
  assert.deepEqual(payslipBreakdown(slip, 'gross'), { total: 2800, entries: [
    { name: 'Employee deductions', amount: 475 }, { name: 'Nett pay', amount: 2300 },
  ] });
});

test('earnings, deductions and conditional bonus use original line amounts', () => {
  assert.equal(payslipBonus(slip), 200);
  assert.equal(payslipBonus({ ...slip, earnings: [slip.earnings[0]] }), 0);
  assert.deepEqual(payslipLines(slip, 'deductions').map(({ amount }) => amount), [460, 15]);
  assert.deepEqual(payslipLines(slip, 'earnings').map(({ amount }) => amount), [2600, 200]);
});

test('active details reject a different period or provider and only open a valid stored document', () => {
  assert.equal(exactPayslip([{ ...slip, provider: 'Other' }, { ...slip, salaryMonth: '2026-11-01' }], slip), null);
  assert.equal(exactPayslip([slip], { ...slip, salaryMonth: '2026-12-01' }), slip);
  assert.equal(hasPayslipDocument(slip), true);
  assert.equal(hasPayslipDocument({ documentId: null }), false);
  assert.equal(hasPayslipDocument({ documentId: 0 }), false);
});
