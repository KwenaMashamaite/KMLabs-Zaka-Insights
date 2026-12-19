import assert from 'node:assert/strict';
import test from 'node:test';
import { creditTarget, creditUsage, isEligibleCreditAccount, latestCombinedCreditSnapshot } from '../src/features/accounts/viewmodels/creditUtilization.ts';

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

test('landing summary uses the latest valid statement date and its exact balance and limit', () => {
  const points = [
    { date: '2026-12-01T00:00:00Z', utilizedAmount: 110, creditLimit: 100 },
    { date: 'bad', utilizedAmount: 800, creditLimit: 100 },
    { date: '2026-10-01', utilizedAmount: 35, creditLimit: 175 },
  ];
  const snapshot = latestCombinedCreditSnapshot({ creditLimit: 900, points });
  assert.equal(Math.round(snapshot.percent), 110);
  assert.deepEqual({ ...snapshot, percent: Math.round(snapshot.percent) },
    { date: '2026-12-01', used: 110, limit: 100, percent: 110, progress: 100 });
  assert.deepEqual(latestCombinedCreditSnapshot({ points: [{ ...points[0], utilizedAmount: 0 }] }), {
    date: '2026-12-01', used: 0, limit: 100, percent: 0, progress: 0,
  });
  assert.equal(latestCombinedCreditSnapshot({ points: [] }), undefined);
  assert.equal(latestCombinedCreditSnapshot({ points: [{ ...points[0], creditLimit: 0 }, points[2]] }), undefined);
});
