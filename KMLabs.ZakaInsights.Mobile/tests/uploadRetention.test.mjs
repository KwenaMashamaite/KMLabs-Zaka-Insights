import assert from 'node:assert/strict';
import test from 'node:test';
import { uploadRetentionState } from '../src/features/uploads/models/uploadRetention.ts';
import { documentPasswordGate } from '../src/features/uploads/viewmodels/documentPasswordRules.ts';

test('only the selected upload type with explicitly disabled retention bypasses the password', () => {
  const flags = [
    { name: 'PersistBankStatementDocuments', enabled: true },
    { name: 'PersistTransactionImportDocuments', enabled: false },
    { name: 'PersistPaySlipDocuments', enabled: true },
    { name: 'PersistBenefitStatementDocuments', enabled: false },
  ];
  const missingPassword = { activity: 'idle', data: { isSet: false } };
  for (const [mode, expected] of [['statements', 'required'], ['transactions', 'ready'],
    ['payslips', 'required'], ['benefits', 'ready']]) {
    assert.equal(documentPasswordGate(missingPassword, uploadRetentionState(mode, flags)), expected);
  }
});

test('missing or invalid feature state never bypasses the normal password gate', () => {
  const missingPassword = { activity: 'idle', data: { isSet: false } };
  for (const flags of [undefined, [], [{ name: 'PersistBankStatementDocuments', enabled: 'false' }]]) {
    assert.equal(documentPasswordGate(missingPassword, uploadRetentionState('statements', flags)), 'required');
  }
  assert.equal(documentPasswordGate({ activity: 'initial' }, false), 'ready');
  assert.equal(documentPasswordGate({ activity: 'idle', failure: {} }, false), 'ready');
  assert.equal(documentPasswordGate({ activity: 'idle', failure: {} }, true), 'unavailable');
});
