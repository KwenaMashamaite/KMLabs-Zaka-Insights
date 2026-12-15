import assert from 'node:assert/strict';
import test from 'node:test';
import { buildSalaryHistory, initialSalaryHistoryFilters, salaryChartDomain, validateHistoryDates } from '../src/features/salary/viewmodels/salaryHistorySeries.ts';

const fixture = [
  { salaryMonth: '2026-10-01T00:00:00Z', provider: 'Sage', costToCompany: 250, grossPay: 200, nettPay: 150, totalDeductions: 50 },
  { salaryMonth: '2026-12-01T00:00:00Z', provider: 'Sage', costToCompany: 300, grossPay: 220, nettPay: 190, totalDeductions: 30 },
  { salaryMonth: '2026-12-01T00:00:00Z', provider: 'Other', costToCompany: 120, grossPay: 100, nettPay: 80, totalDeductions: 20 },
];
const defaults = initialSalaryHistoryFilters(new Date('2026-12-16T00:00:00Z'));

test('rolling provider history ends on the latest imported month and preserves sums and gaps', () => {
  const result = buildSalaryHistory(fixture, { ...defaults, period: '3months' });
  assert.deepEqual(result.points.map(({ nett }) => nett), [150, 0, 270]);
  assert.equal(result.latest.ctc, 420);
  const selected = buildSalaryHistory(fixture, { ...defaults, period: '3months', provider: 'sage' });
  assert.equal(selected.latest.nett, 190);
  assert.equal(selected.latest.deductions, 30);
});

test('custom history validates real dates and does not imply salary where nothing was imported', () => {
  assert.match(validateHistoryDates('2026-02-30', '2026-03-01'), /valid/);
  assert.match(validateHistoryDates('2026-12-01', '2026-11-01'), /after/);
  assert.deepEqual(buildSalaryHistory(fixture, { ...defaults, period: 'custom', from: '2026-11-01', to: '2026-11-30' }).points, []);
  assert.deepEqual(buildSalaryHistory(fixture, { ...defaults, period: 'custom', from: '2026-10-29', to: '2026-11-30' }).points.map(({ gross }) => gross), [200, 0]);
});

test('the axis is based on visible values, including negative amounts', () => {
  assert.deepEqual(salaryChartDomain([{ ctc: 520, gross: 300, nett: 275, deductions: -10 }], ['gross', 'deductions']), { min: -10, max: 300 });
  assert.deepEqual(salaryChartDomain([{ ctc: 520, gross: 300, nett: 275, deductions: -10 }], ['nett']), { min: 0, max: 275 });
});
