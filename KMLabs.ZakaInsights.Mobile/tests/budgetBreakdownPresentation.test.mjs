import assert from 'node:assert/strict';
import test from 'node:test';
import './support/typescript.mjs';
const { breakdownData, ringParts, targetDifference } = await import('../src/features/budgets/viewmodels/budgetBreakdownPresentation.ts');

const rows = [
  { id: 1, name: 'Rent', icon: 'rent', amount: 400, spentAmount: 425 },
  { id: 2, name: 'Groceries', icon: 'groceries', amount: 200, spentAmount: 0 },
  { id: 3, name: 'Savings', icon: 'savings', amount: 100, spentAmount: 500 },
  { id: 4, name: 'Other Income', icon: 'income', amount: 0, spentAmount: 650, isSystemGenerated: true },
];

test('comparison rings independently sum actual and target, keeping colour stable across sort orders', () => {
  const actual = breakdownData(rows, 'actual', 0, 'dark');
  const budgeted = breakdownData(rows, 'budgeted', 0, 'dark');
  const comparison = breakdownData(rows, 'expectations', 0, 'dark');
  assert.equal(comparison.total, 925);
  assert.equal(comparison.targetTotal, 700);
  assert.equal(comparison.maximum, 500);
  assert.equal(actual.rows.find(({ key }) => key === '1').color, budgeted.rows[0].color);
  const actualParts = ringParts(comparison.rows, 'amount', comparison.total);
  const targets = ringParts(comparison.rows, 'target', comparison.targetTotal);
  assert.equal(actualParts.length, 2);
  assert.equal(targets.length, 3);
  assert.equal(targets.find(({ key }) => key === '1').color, actualParts.find(({ key }) => key === '1').color);
  assert.ok(Math.abs(targets.reduce((sum, { fraction }) => sum + fraction, 0) - 1) < 1e-8);
  assert.deepEqual(ringParts(comparison.rows, 'amount', 0), []);
});

test('variance uses cents and never invents a target for unallocated spending', () => {
  assert.deepEqual(targetDifference(0.1 + 0.2, 0.3), { amount: 0, status: 'at' });
  assert.deepEqual(targetDifference(425, 400), { amount: 25, status: 'over' });
  assert.deepEqual(targetDifference(0, 200), { amount: 200, status: 'under' });
  assert.equal(targetDifference(500, null), undefined);
});
