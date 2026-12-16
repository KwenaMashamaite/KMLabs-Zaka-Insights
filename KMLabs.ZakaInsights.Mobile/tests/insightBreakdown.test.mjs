import assert from 'node:assert/strict';
import test from 'node:test';
import { insightCategoryRows, insightSpendingRows } from '../src/features/insights/viewmodels/insightBreakdown.ts';

test('category summaries preserve separate server money-in, money-out and fees', () => {
  const rows = insightCategoryRows([{ name: 'Money in', items: [{ name: 'Food', amount: 30 }] },
    { name: 'Money out', items: [{ name: 'Food', amount: 100 }] }, { name: 'Fees', items: [{ name: 'Food', amount: 3 }] },
    { name: 'Net movement', items: [{ name: 'Food', amount: 600 }] }]);
  assert.deepEqual(rows, [{ category: 'Food', totals: { 'money in': 30, 'money out': 100, fees: 3 } }]);
});
test('merchant charts exclude matched transfers and split parents without changing exact transaction rows', () => {
  const chart = insightSpendingRows([{ description: 'Shop', moneyOut: 100 }, { description: 'Shop', moneyOut: 80, isSplitParent: true },
    { description: 'Transfer', moneyOut: 40, isMatchedInternalTransfer: true }, { description: 'Fee', fee: 3 }]);
  assert.deepEqual(chart, [{ name: 'Shop', amount: 100, percentage: 1 }]);
});

test('aggregate summaries preserve server ordering by amount and retain negative values', async () => {
  const { aggregateInsightItems } = await import('../src/features/insights/viewmodels/insightBreakdown.ts');
  assert.deepEqual(aggregateInsightItems({ items: [{ name: 'A', amount: -10 }, { name: 'B', amount: 30 }] }), [
    { name: 'B', amount: 30, percentage: .75 }, { name: 'A', amount: -10, percentage: .25 },
  ]);
  assert.deepEqual(aggregateInsightItems(), []);
});
