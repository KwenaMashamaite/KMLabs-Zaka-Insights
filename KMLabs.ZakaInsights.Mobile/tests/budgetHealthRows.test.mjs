import assert from 'node:assert/strict';
import test from 'node:test';
import { budgetHealthRows } from '../src/features/reports/viewmodels/budgetHealthRows.ts';
import { budgetReportStatus } from '../src/features/reports/viewmodels/budgetReportSnapshot.ts';

test('budget health respects status from the report and sorts exact items by real impact', () => {
  const rows = [{ budgetItemId: 1, name: 'A', status: 2, variance: -40 }, { budgetItemId: 2, name: 'B', status: 'TargetNotMet', variance: -80 },
    { budgetItemId: 3, name: 'C', status: 3, variance: -400 }];
  assert.deepEqual(budgetHealthRows(rows, 'TargetNotMet', budgetReportStatus).map(({ budgetItemId, impact }) => [budgetItemId, impact]), [[2, 80], [1, 40]]);
  assert.deepEqual(budgetHealthRows(rows, 'DoingOkay', budgetReportStatus), []);
});
