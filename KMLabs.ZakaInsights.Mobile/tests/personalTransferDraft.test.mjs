import assert from 'node:assert/strict';
import test from 'node:test';
import { canPairTransferAccounts, personalTransferRequest, transferExamples } from '../src/features/transactions/viewmodels/personalTransferDraft.ts';

const a = { provider: 'Bank A', accountNumber: '001' };
const b = { provider: 'Bank A', accountNumber: '002' };
const c = { provider: 'Bank B', accountNumber: '001' };
test('transfer rules require distinct eligible accounts and preserve both independent scopes', () => {
  assert.equal(canPairTransferAccounts(a, a, 0), false);
  assert.equal(canPairTransferAccounts(a, b, 1), false);
  assert.equal(canPairTransferAccounts(a, c, 0), false);
  assert.equal(canPairTransferAccounts(a, c, 1), true);
  assert.equal(personalTransferRequest('Rule', 1, a, c, 10, 11, false, false), undefined);
  assert.deepEqual(personalTransferRequest(' Rule ', 1, a, c, 10, 11, false, true), {
    name: 'Rule', type: 1, sourceProvider: 'Bank A', sourceAccountNumber: '001', sourceTransactionId: 10,
    destinationProvider: 'Bank B', destinationAccountNumber: '001', destinationTransactionId: 11,
    applyToExistingTransactions: false, applyToFutureTransactions: true,
  });
});
test('picker keeps eligible transactions on separate dates and removes repeated records', () => {
  const row = { ...a, id: 3, moneyOut: 15, moneyIn: null, date: '2026-03-01', description: 'TRANSFER', category: 'Payment' };
  const next = { ...row, id: 4, date: '2026-04-01' };
  assert.deepEqual(transferExamples([row, next, next, { ...row, ...c, id: 99 }, { ...row, id: 8, isSplitParent: true },
    { ...row, id: 7, moneyIn: 5, moneyOut: null }], a, 'out'), [next, row]);
});
