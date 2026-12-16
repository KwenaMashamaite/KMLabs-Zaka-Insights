import assert from 'node:assert/strict';
import test from 'node:test';
import { confirmedImportedRemoval, importedAccountPath } from '../src/features/accounts/viewmodels/importedAccountRemoval.ts';

test('imported account removal encodes the exact provider and identifier and requires acknowledgement', () => {
  assert.equal(importedAccountPath({ provider: 'bank-test', accountNumber: '007/01' }), '/api/financial-data/providers/bank-test/accounts/007%2F01');
  assert.equal(importedAccountPath({ provider: 'bank-test', accountNumber: '' }), undefined);
  assert.equal(confirmedImportedRemoval('{"success":true}'), true);
  assert.equal(confirmedImportedRemoval('{"success":"true"}'), false);
});

test('statement deletion encodes the account and selects only a valid calendar month', async () => {
  const { importedStatementRemovalPath } = await import('../src/features/accounts/viewmodels/importedAccountRemoval.ts');
  const scope = { provider: 'Capitec', accountNumber: '002 / 034' };
  assert.equal(importedStatementRemovalPath(scope, '2026-09'), '/api/financial-data/providers/Capitec/accounts/002%20%2F%20034/statements/2026/9');
  assert.equal(importedStatementRemovalPath(scope, '2026-13'), undefined);
  assert.equal(importedStatementRemovalPath(scope, '2026-09-01'), undefined);
  assert.equal(importedStatementRemovalPath(scope, '0000-10'), undefined);
});
