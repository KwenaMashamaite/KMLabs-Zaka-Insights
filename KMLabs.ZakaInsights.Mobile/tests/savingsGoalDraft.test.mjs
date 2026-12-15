import assert from 'node:assert/strict';
import test from 'node:test';
import { eligibleGoalAccounts, savingsGoalDraft } from '../src/features/savings/viewmodels/savingsGoalDraft.ts';

const account = { provider: 'A', accountNumber: '123' };
const form = { name: ' Trip ', amount: '500,50', start: '2026-03', due: '2026-04' };

test('goal form follows server calendar boundaries and refuses past start months', () => {
  assert.deepEqual(savingsGoalDraft(form, account, [], undefined, '2026-02-16'),
    { request: { name: 'Trip', targetAmount: 500.50, startDate: '2026-03-01', targetDate: '2026-04-30' } });
  assert.match(savingsGoalDraft(form, account, [], undefined, '2026-03-02').error, /begin today/);
  assert.match(savingsGoalDraft({ ...form, due: '2027-01' }, account, [], undefined, '2026-02-16').error, /current year/);
});

test('overlap is inclusive, editing preserves savings and targets, and ambiguous account numbers are not offered', () => {
  const active = { id: 1, status: 'In progress', accountNumber: '123', startDate: '2026-04-01', targetDate: '2026-05-31',
    savedAmount: 20, targets: [{ targetAmount: 550 }] };
  assert.match(savingsGoalDraft(form, account, [active], undefined, '2026-02-16').error, /overlaps/);
  assert.match(savingsGoalDraft(form, account, [active], active, '2026-02-16').error, /existing targets/);
  assert.deepEqual(eligibleGoalAccounts([account, { ...account, provider: 'B' }]), []);
});
