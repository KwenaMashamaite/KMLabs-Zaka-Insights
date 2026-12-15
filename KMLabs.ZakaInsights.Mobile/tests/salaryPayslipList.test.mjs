import assert from 'node:assert/strict';
import test from 'node:test';
import { filterPaySlips, formatSalaryMonth, payslipProviders } from '../src/features/salary/viewmodels/salaryPayslipList.ts';

const base = { costToCompanyItems: [], earnings: [], deductions: [] };
const records = [
  { ...base, id: 1, provider: 'Sage', salaryMonth: '2026-11-01T00:00:00Z', earnings: [{ name: 'Basic pay' }] },
  { ...base, id: 2, provider: 'Other', salaryMonth: '2026-12-01T00:00:00Z', deductions: [{ name: 'Insurance', description: 'Medical cover' }] },
  { ...base, id: 3, provider: 'sage', salaryMonth: '2026-12-01T00:00:00Z', earnings: [{ name: 'Bonus' }] },
];

test('provider choices are case-insensitive and come from imported payslips', () => {
  assert.deepEqual(payslipProviders(records), ['All', 'Other', 'Sage']);
  assert.deepEqual(payslipProviders([]), ['All']);
});

test('provider and search combine without losing the selected record identity', () => {
  assert.equal(filterPaySlips(records, 'Sage', 'December')[0], records[2]);
  assert.equal(filterPaySlips(records, 'All', 'medical cover')[0], records[1]);
  assert.deepEqual(filterPaySlips(records, 'Sage', 'Insurance'), []);
  assert.deepEqual(filterPaySlips(records, 'Sage', '').map(({ id }) => id), [3, 1]);
  assert.equal(formatSalaryMonth('2026-12-01T00:00:00Z'), 'December 2026');
});
