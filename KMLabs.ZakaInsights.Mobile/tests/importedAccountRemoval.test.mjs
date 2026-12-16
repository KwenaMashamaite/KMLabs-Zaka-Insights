import assert from 'node:assert/strict';
import test from 'node:test';
import { confirmedImportedRemoval, importedAccountPath } from '../src/features/accounts/viewmodels/importedAccountRemoval.ts';

test('imported account removal encodes the exact provider and identifier and requires acknowledgement', () => {
  assert.equal(importedAccountPath({ provider: 'bank-test', accountNumber: '007/01' }), '/api/financial-data/providers/bank-test/accounts/007%2F01');
  assert.equal(importedAccountPath({ provider: 'bank-test', accountNumber: '' }), undefined);
  assert.equal(confirmedImportedRemoval('{"success":true}'), true);
  assert.equal(confirmedImportedRemoval('{"success":"true"}'), false);
});
