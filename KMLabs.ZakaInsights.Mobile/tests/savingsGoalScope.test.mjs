import assert from 'node:assert/strict';
import test from 'node:test';
import { filterSavingsGoals, savingsGoalProgress } from '../src/features/savings/viewmodels/savingsGoalScope.ts';

const accounts = [{ provider: 'A', accountNumber: '1', accountName: 'A savings', displayName: 'Savings' },
  { provider: 'B', accountNumber: '1', accountName: 'B savings', displayName: 'Savings' }];
const goals = [{ id: 1, name: 'Rainy day', accountName: 'A savings', accountNumber: '1', status: 'In progress' },
  { id: 2, name: 'Rainy trip', accountName: 'B savings', accountNumber: '1', status: 'Closed' },
  { id: 3, name: 'Old', accountName: 'Closed account', accountNumber: '2' }];

test('goal filters preserve exact account scope even when account numbers collide', () => {
  assert.deepEqual(filterSavingsGoals(goals, accounts, JSON.stringify(['B', '1']), 'rainy').map(({ id }) => id), [2]);
  assert.deepEqual(filterSavingsGoals(goals, accounts, null, '').map(({ id }) => id), [1, 2]);
  assert.deepEqual(filterSavingsGoals([{ ...goals[0], accountName: 'Savings' }], accounts, JSON.stringify(['A', '1']), ''), []);
});

test('the visual progress bar remains bounded without altering real saved amounts', () => {
  assert.equal(savingsGoalProgress(125, 100), 100);
  assert.equal(savingsGoalProgress(25, 100), 25);
  assert.equal(savingsGoalProgress(15, 0), 0);
});
