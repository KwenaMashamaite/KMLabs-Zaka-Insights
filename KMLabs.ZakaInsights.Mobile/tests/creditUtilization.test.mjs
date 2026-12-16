import assert from 'node:assert/strict';
import test from 'node:test';
import { creditTarget, creditUsage, isEligibleCreditAccount } from '../src/features/accounts/viewmodels/creditUtilization.ts';

test('targets accept only eligible bank credit cards and more than zero through 100 percent', () => {
  assert.equal(isEligibleCreditAccount({ provider: 'Capitec', accountNumber: 'mock', kind: 2 }), true);
  assert.equal(isEligibleCreditAccount({ provider: 'Discovery', accountNumber: 'mock', kind: 'Credit' }), true);
  assert.equal(isEligibleCreditAccount({ provider: 'Discovery', accountNumber: 'mock', kind: 'Savings' }), false);
  assert.equal(isEligibleCreditAccount({ provider: 'Other', accountNumber: 'mock', kind: 2 }), false);
  assert.equal(creditTarget('0'), undefined);
  assert.equal(creditTarget('100'), 100);
  assert.equal(creditTarget('100,1'), undefined);
  assert.equal(creditTarget('12,5'), 12.5);
});
test('history uses each actual limit without inventing percentages', () => {
  assert.equal(creditUsage(0, 100), 0);
  assert.equal(Math.round(creditUsage(110, 100)), 110);
  assert.equal(creditUsage(3, 0), undefined);
});
