import assert from 'node:assert/strict';
import test from 'node:test';
import './support/typescript.mjs';
const { budgetPeriodHealth } = await import('../src/features/budgets/viewmodels/budgetPeriodHealth.ts');

const item = (id, name, amount, spentAmount, extra = {}) => ({ id, name, amount, spentAmount, ...extra });

test('matches the example: R10,484.52 over minus R8,653.08 under is R1,831.44 over', () => {
  const h = budgetPeriodHealth([
    item(1, 'Over', 10_000, 20_484.52),
    item(2, 'Under', 21_835.25, 13_182.17),
    item(3, 'Part of Over', 99, 900, { isComponent: true }),
    item(4, 'Other Income', 0, 1_000, { isSystemGenerated: true }),
  ]);
  assert.deepEqual([h.planned, h.spent, h.overspend, h.underspend, h.net], [3183525, 3366669, 1048452, 865308, 183144]);
  assert.equal(h.net, h.spent - h.planned);
  assert.equal(h.percent.toFixed(1), '5.8');
  assert.equal(h.offsetPercent.toFixed(1), '82.5');
  assert.deepEqual(h.impact.over.map(({ id }) => id), [1]);
  assert.deepEqual(h.impact.under.map(({ id }) => id), [2]);
});

test('includes unallocated spending at zero plan and ranks the biggest impact on each side', () => {
  const h = budgetPeriodHealth([
    item(1, 'Unallocated transactions', 100, 0.06, { isSystemGenerated: true }),
    item(2, 'Food', 40, 40.01),
    item(3, 'Fuel', 29.99, 5),
    item(4, 'Savings', 0.3, 0.1 + 0.2, { isMinimumAmount: true }),
  ]);
  assert.deepEqual(h.impact.over.map(({ id, variance }) => [id, variance]), [[1, 6], [2, 1]]);
  assert.deepEqual(h.impact.under.map(({ id, variance }) => [id, variance]), [[3, -2499]]);
  assert.equal(h.net, -2492);
  assert.equal(h.offsetPercent, 100);
});

test('represents on-budget, one-sided, and no-plan data without false ratios', () => {
  const empty = budgetPeriodHealth([]);
  assert.equal(empty.hasData, false);
  assert.equal(empty.percent, null);
  assert.equal(empty.offsetPercent, null);
  const onlyOver = budgetPeriodHealth([item(1, 'Food', 0, 10)]);
  assert.equal(onlyOver.hasData, true);
  assert.equal(onlyOver.percent, null);
  assert.equal(onlyOver.offsetPercent, 0);
  const offsets = budgetPeriodHealth([item(1, 'Food', 10, 20), item(2, 'Fuel', 10, 0)]);
  assert.equal(offsets.offsetPercent, 100);
  assert.equal(offsets.net, 0);
  const onlyUnder = budgetPeriodHealth([item(1, 'Fuel', 10, 0)]);
  assert.equal(onlyUnder.offsetPercent, null);
  assert.equal(onlyUnder.percent, 100);
});
