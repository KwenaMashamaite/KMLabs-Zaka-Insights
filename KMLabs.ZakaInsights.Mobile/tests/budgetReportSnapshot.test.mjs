import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetReportSnapshot, budgetReportStatus } from '../src/features/reports/viewmodels/budgetReportSnapshot.ts';

const row = (budgetItemId, status, target, spent) => ({ budgetItemId, status, target, spent });

test('report uses server status and prioritises minimum targets before overspending detail', () => {
  const rows = [row(42, 0, 100, 125), row(17, 'TargetNotMet', 75, 50), row(28, 3, 150, 100)];
  const result = budgetReportSnapshot(rows, true);
  assert.equal(result.target, 325);
  assert.equal(result.spent, 275);
  assert.equal(result.variance, -50);
  assert.equal(result.health, 'Needs attention');
  assert.deepEqual(result.priority, [rows[1]]);
  assert.equal(budgetReportSnapshot(rows, false).health, 'Overspent');
});

test('missing and unknown report data never get an invented health status', () => {
  assert.equal(budgetReportSnapshot([], true).health, undefined);
  assert.equal(budgetReportStatus(99), undefined);
  assert.equal(budgetReportSnapshot([row(1, 99, 0, 1)], true).health, undefined);
  assert.equal(budgetReportSnapshot([row(1, 0, 0, 1)], true).usage, 100);
});
