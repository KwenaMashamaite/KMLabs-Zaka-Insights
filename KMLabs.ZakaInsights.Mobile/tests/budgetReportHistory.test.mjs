import assert from 'node:assert/strict';
import test from 'node:test';
import { mergeReportHistory, reportHistoryKey } from '../src/features/reports/viewmodels/mergeReportHistory.ts';

const row = (budgetId, month, spent) => ({ budgetId, month, periodStartDate: month, spent });
test('pagination retains loaded records and advances by raw page length, not deduplicated row count', () => {
  const april = row(3, '2026-04-01', 40);
  const march = row(3, '2026-03-01', 30);
  const february = row(5, '2026-02-01', 20);
  const page = mergeReportHistory(undefined, { history: [april, march], historyTotalCount: 4 });
  const combined = mergeReportHistory(page, { history: [{ ...march, spent: 999 }, february], historyTotalCount: 4 });
  assert.deepEqual(combined, { rows: [april, march, february], total: 4, offset: 4 });
  assert.notEqual(reportHistoryKey(april), reportHistoryKey(march));
  assert.deepEqual(page.rows, [april, march]);
});
