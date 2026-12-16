import assert from 'node:assert/strict';
import test from 'node:test';
import { readLoanOverview } from '../src/features/loans/viewmodels/loanOverview.ts';

test('loan overview preserves server debt amounts and share rather than computing fake data', () => {
  const summary = { totalDebt: 12800, categories: [{ category: 'credit-cards', displayName: 'Credit cards', amountOwed: 12800, percentage: 100 }] };
  assert.deepEqual(readLoanOverview(summary), summary);
  assert.deepEqual(readLoanOverview({ totalDebt: 0, categories: [] }), { totalDebt: 0, categories: [] });
  assert.throws(() => readLoanOverview({ ...summary, totalDebt: null }));
});
