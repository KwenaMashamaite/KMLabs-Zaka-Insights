import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetHealthChartLabel, budgetHealthChartRows } from '../src/features/reports/viewmodels/budgetHealthRows.ts';

test('health chart preserves Web impact rules and ranking limits', () => {
  const sample = [
    { name: 'Normal', status: 'DoingOkay', variance: -12 },
    { name: 'Minimum', status: 'DoingOkay', variance: 8, isMinimumAmount: true },
    { name: 'Negative minimum', status: 'DoingOkay', variance: -50, isMinimumAmount: true },
    { name: 'Other scope', status: 'Overspending', variance: 90 },
  ];
  assert.deepEqual(budgetHealthChartRows(sample, 'DoingOkay', (x) => x).map((x) => x.impact), [12, 8, 0]);
  assert.equal(budgetHealthChartRows(Array.from({ length: 16 }, (_, i) => ({ name: String(i), status: 'Overspending', variance: i })), 'Overspending', (x) => x).length, 12);
  assert.equal(budgetHealthChartLabel('DoingOkay', true), 'Healthy remaining');
});
