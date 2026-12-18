import assert from 'node:assert/strict';
import test from 'node:test';
import { filterPaySlips, formatSalaryMonth, groupPayslipsByYear, payslipMonth, payslipProviders } from '../src/features/salary/viewmodels/salaryPayslipList.ts';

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

test('payslip years count distinct months after filtering instead of counting multiple providers twice', () => {
  const history = [...records, { ...base, id: 4, provider: 'Sage', salaryMonth: '2025-10-01' },
    { ...base, id: 5, provider: 'Sage', salaryMonth: '2024-12-01' },
    { ...base, id: 6, provider: 'Sage', salaryMonth: 'invalid' }];
  const years = groupPayslipsByYear(filterPaySlips(history, 'All', ''));
  assert.deepEqual(years.map(({ year, monthCount }) => [year, monthCount]), [
    ['2026', 2], ['2025', 1], ['2024', 1], [undefined, 0],
  ]);
  assert.deepEqual(years[0].entries.map(({ id }) => id), [2, 3, 1]);
  assert.deepEqual(groupPayslipsByYear(filterPaySlips(history, 'All', 'Bonus')).map(({ year, monthCount }) => [year, monthCount]), [['2026', 1]]);
  assert.deepEqual(payslipMonth('2026-09-01T00:00:00Z'), { year: '2026', number: '09', name: 'September' });
  assert.equal(payslipMonth('2026-13-01'), undefined);
});
