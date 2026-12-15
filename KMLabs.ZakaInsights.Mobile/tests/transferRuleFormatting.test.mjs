import assert from 'node:assert/strict';
import test from 'node:test';
import { transferRuleAccount, transferRuleScope, transferRuleType } from '../src/features/transactions/viewmodels/transferRuleFormatting.ts';

test('transfer labels retain system enum types, server flags and masked accounts', () => {
  assert.equal(transferRuleType(0), 'Between accounts');
  assert.equal(transferRuleType('CrossBank'), 'Between banks');
  assert.equal(transferRuleScope({ applyToExistingTransactions: true, applyToFutureTransactions: true }), 'Existing and future transactions');
  assert.equal(transferRuleScope({ applyToExistingTransactions: false, applyToFutureTransactions: true }), 'Future transactions');
  assert.equal(transferRuleScope({ applyToExistingTransactions: false, applyToFutureTransactions: false }), 'No application scope');
  assert.equal(transferRuleAccount('123456789'), 'Account ending 6789');
  assert.equal(transferRuleAccount(null), 'Any account');
});
