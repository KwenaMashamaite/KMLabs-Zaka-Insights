import assert from 'node:assert/strict';
import test from 'node:test';
import { buildSalaryIncrease, initialSalaryHistoryFilters, salaryIncreaseDelta } from '../src/features/salary/viewmodels/salaryHistorySeries.ts';

const pay = (salaryMonth, grossPay, provider = 'Sage') => ({
  provider, salaryMonth, grossPay, costToCompany: grossPay + 5, totalDeductions: 5, nettPay: grossPay - 5,
});

test('salary increase compares only actual scoped months and sums all payslips within each month', () => {
  const rows = [pay('2026-03-01', 200), pay('2026-01-01', 70), pay('2026-01-01', 30),
    pay('2025-12-01', 500), pay('2026-03-01', 900, 'Other')];
  const filters = { ...initialSalaryHistoryFilters(), provider: 'Sage', period: '3months' };
  const result = buildSalaryIncrease(rows, filters);
  assert.equal(result.earlier.month.slice(0, 7), '2026-01');
  assert.equal(result.earlier.gross, 100);
  assert.equal(result.later.gross, 200);
  assert.deepEqual(salaryIncreaseDelta(result.earlier.gross, result.later.gross), { delta: 100, percentage: 100 });
});

test('custom day boundaries and zero denominators never manufacture a comparison', () => {
  const filters = { ...initialSalaryHistoryFilters(), period: 'custom', from: '2026-01-02', to: '2026-03-01' };
  assert.equal(buildSalaryIncrease([pay('2026-01-01', 10), pay('2026-03-01', 20)], filters), undefined);
  assert.deepEqual(salaryIncreaseDelta(0, 50), { delta: 50, percentage: undefined });
  assert.deepEqual(salaryIncreaseDelta(100, 90), { delta: -10, percentage: -10 });
});
