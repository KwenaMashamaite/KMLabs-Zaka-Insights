import assert from 'node:assert/strict';
import test from 'node:test';
import { sameInsightScope } from '../src/features/insights/viewmodels/insightScope.ts';

test('insight movement can only be retained for the same committed filter and sort', () => {
  const first = { month: '2026-12', providers: ['A'], accountSelections: [{ provider: 'A', accountNumber: '321' }],
    fromDate: '2026-12-01', toDate: '2026-12-30', sort: { sortBy: 1, direction: 2 }, minimumAmount: '10' };
  assert.equal(sameInsightScope(first, { ...first }), true);
  for (const change of [{ providers: ['B'] }, { toDate: '2026-12-31' }, { minimumAmount: '15' }, { sort: { sortBy: 2, direction: 1 } }]) {
    assert.equal(sameInsightScope(first, { ...first, ...change }), false);
  }
});
