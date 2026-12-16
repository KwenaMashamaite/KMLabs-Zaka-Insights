import assert from 'node:assert/strict';
import test from 'node:test';
import { canCloseSavingsGoal, confirmedClosedGoal } from '../src/features/savings/viewmodels/closeSavingsGoal.ts';

test('only an in-progress goal at or over its actual target can close', () => {
  const goal = { status: 'In progress', targetAmount: 100, savedAmount: 100 };
  assert.ok(canCloseSavingsGoal(goal));
  assert.equal(canCloseSavingsGoal({ ...goal, savedAmount: 99.99 }), false);
  assert.equal(canCloseSavingsGoal({ ...goal, status: 'Met' }), false);
});

test('closure requires confirmed identity, state and completion date', () => {
  const selected = { id: 3, accountNumber: 'example' };
  const payload = { ...selected, status: 'Met', completedAtUtc: '2026-01-01T12:00:00Z', targets: [] };
  assert.ok(confirmedClosedGoal(selected, payload));
  assert.equal(confirmedClosedGoal(selected, { ...payload, id: 4 }), false);
  assert.equal(confirmedClosedGoal(selected, { ...payload, completedAtUtc: null }), false);
});
