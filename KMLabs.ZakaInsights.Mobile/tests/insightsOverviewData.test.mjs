import assert from 'node:assert/strict';
import test from 'node:test';
import { financialMovement, financialPosition } from '../src/features/insights/viewmodels/insightsOverviewData.ts';

test('position uses transactional cash plus savings less authoritative debt, not credit balances', () => {
  const accounts = [{ kind: 1, availableBalance: 700 }, { kind: 'Savings', currentBalance: 450 }, { kind: 2, currentBalance: -900 }];
  assert.deepEqual(financialPosition(accounts, { totalDebt: 300 }, false), { cash: 700, savings: 450, debt: 300, net: 850 });
});

test('missing or stale contributors do not produce a false combined balance', () => {
  const accounts = [{ kind: 1, currentBalance: null }, { kind: 3, currentBalance: 100 }];
  assert.deepEqual(financialPosition(accounts, undefined, false), { cash: null, savings: 100, debt: null, net: null });
  assert.equal(financialPosition([{ kind: 1, currentBalance: 100 }], { totalDebt: 0 }, true).net, null);
  assert.equal(financialPosition(undefined, { totalDebt: 0 }, false).debt, 0);
});

test('movement preserves server summary semantics and keeps absent fields unavailable', () => {
  assert.deepEqual(financialMovement([{ name: 'Money in', total: 300 }, { name: 'Net movement', total: 190 }]),
    { moneyIn: 300, moneyOut: null, net: 190 });
});
