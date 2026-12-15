import assert from 'node:assert/strict';
import test from 'node:test';
import { ledgerGraphSeries } from '../src/features/transactions/viewmodels/ledgerGraphSeries.ts';

const tx = (id, overrides) => ({ id, provider: 'Bank A', accountNumber: '1234', date: '2026-03-02',
  moneyIn: 0, moneyOut: 0, fee: 0, isSplitParent: false, isMatchedInternalTransfer: false, ...overrides });

test('movement excludes split parents and transfers; daily spend and average count the eligible fee only once', () => {
  const rows = [tx(1, { moneyOut: 100, fee: 3, isSplitParent: true }),
    tx(2, { parentTransactionId: 1, moneyOut: 40, fee: 3 }), tx(3, { parentTransactionId: 1, moneyOut: 60 }),
    tx(4, { moneyIn: 200 }), tx(5, { moneyOut: 1000, fee: 5, isMatchedInternalTransfer: true })];
  const get = (kind) => ledgerGraphSeries(kind, rows, []);
  assert.deepEqual(get('cash'), [{ label: '2026-03', values: [200, 100] }]);
  assert.deepEqual(get('net')[0].values, [100]);
  assert.deepEqual(get('daily'), [{ label: '2026-03-02', values: [103] }]);
  assert.deepEqual(get('volume')[0].values, [3]);
  assert.deepEqual(get('average')[0].values, [101]);
});

test('balances use the last observed amount of each account and skip months with incomplete coverage', () => {
  const rows = [tx(1, { balance: 100 }), tx(2, { balance: 150 }), tx(3, { provider: 'Bank B', balance: -25 }),
    tx(4, { date: '2026-04-01', balance: 210 }), tx(5, { parentTransactionId: 2, balance: 999 })];
  assert.deepEqual(ledgerGraphSeries('balance', rows, []), [{ label: '2026-03', values: [125] }]);
  assert.deepEqual(ledgerGraphSeries('balance', [], []), []);
});

test('category charts use the scoped API summary, not amounts recalculated from visible rows', () => {
  const summary = [{ name: 'Money out', total: 55, items: [{ name: 'Food', amount: 40 }, { name: '', amount: 15 }] }];
  assert.deepEqual(ledgerGraphSeries('spending', [], summary), [{ label: 'Food', values: [40] }, { label: 'Uncategorised', values: [15] }]);
  assert.deepEqual(ledgerGraphSeries('fees', [], summary), []);
});
