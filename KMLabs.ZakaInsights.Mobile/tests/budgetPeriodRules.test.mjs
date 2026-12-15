import assert from 'node:assert/strict';
import test from 'node:test';
import { canonicalBudgetMonth, isBudgetPeriodReadOnly, nextUncoveredBudgetMonth, validateBudgetPeriod } from '../src/features/budgets/viewmodels/budgetPeriodRules.ts';

const existing = [{ id: 1, fromMonth: '2027-01-01T00:00:00Z', toMonth: '2027-02-01T00:00:00Z' }];
const january = '2027-01-01';
const february = '2027-02-01';
const march = '2027-03-01';

test('period proposal begins at the next uncovered month, across year boundaries', () => {
  assert.equal(nextUncoveredBudgetMonth(existing, new Date(2026, 11, 14)), march);
  assert.equal(canonicalBudgetMonth(existing[0].fromMonth), january);
});

test('creation only accepts one non-overlapping calendar month', () => {
  assert.match(validateBudgetPeriod('100', '25', january, january, existing).months, /overlaps/);
  assert.match(validateBudgetPeriod('100', '25', february, march, existing).months, /one budget period/);
  assert.deepEqual(validateBudgetPeriod('100', '31', march, march, existing), { amount: null, payDay: null, months: null });
});

test('draft edits skip their own overlap but reject bad amounts, days and dates', () => {
  assert.equal(validateBudgetPeriod('99', '15', january, february, existing, existing[0]).months, null);
  assert.match(validateBudgetPeriod('10', '1', march, january, existing, existing[0]).months, /start month/);
  const invalid = validateBudgetPeriod('Infinity', '1.5', '2027-13-01', march, existing);
  assert.ok(invalid.amount && invalid.payDay && invalid.months);
});

test('committed, allocated or finalized periods are always read-only', () => {
  assert.equal(isBudgetPeriodReadOnly({ isCommitted: true }), true);
  assert.equal(isBudgetPeriodReadOnly({ isFinalized: true }), true);
  assert.equal(isBudgetPeriodReadOnly({ budgetItemCount: 1 }), true);
  assert.equal(isBudgetPeriodReadOnly({ isCommitted: false, isFinalized: false, budgetItemCount: 0 }), false);
});
