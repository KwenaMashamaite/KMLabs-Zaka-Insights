import assert from 'node:assert/strict';
import test from 'node:test';
import { goalTargetMonths, targetDraftResult } from '../src/features/savings/viewmodels/monthlyTargets.ts';

test('target months normalise to month end and repeating uses the actual goal period', () => {
  const goal = { status: 'In progress', startDate: '2026-01-01', targetDate: '2026-03-31', targetAmount: 100, targets: [] };
  const draft = { name: 'Equipment', amount: '25', month: '2026-02', repeat: true };
  assert.deepEqual(goalTargetMonths(goal.startDate, goal.targetDate), ['2026-01', '2026-02', '2026-03']);
  assert.equal(targetDraftResult(goal, draft, undefined, '2026-01-12').targetDate, '2026-02-28');
  assert.match(targetDraftResult(goal, draft, undefined, '2026-02-21').error, /past/);
  assert.match(targetDraftResult(goal, { ...draft, amount: '50' }, undefined, '2026-01-12').error, /exceed/);
  assert.match(targetDraftResult({ ...goal, targets: [{ id: 7, targetDate: '2026-03-31', targetAmount: 15 }] }, draft, undefined, '2026-01-12').error, /already exists/);
});
