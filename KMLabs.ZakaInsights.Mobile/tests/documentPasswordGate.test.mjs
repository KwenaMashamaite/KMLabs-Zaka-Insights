import assert from 'node:assert/strict';
import test from 'node:test';
import { documentPasswordGate, documentPasswordPayload, validateDocumentPassword } from '../src/features/uploads/viewmodels/documentPasswordRules.ts';

const status = (isSet, activity = 'idle', failure = null) => ({ data: isSet === undefined ? undefined : { isSet }, activity, failure });

test('upload gate stays closed on unknown, revalidating, missing or failed status', () => {
  assert.equal(documentPasswordGate(status(undefined)), 'checking');
  assert.equal(documentPasswordGate(status(true, 'refresh')), 'checking');
  assert.equal(documentPasswordGate(status(true, 'idle', { kind: 'connection' })), 'unavailable');
  assert.equal(documentPasswordGate(status(false)), 'required');
  assert.equal(documentPasswordGate(status(true)), 'ready');
});

test('initial setup requires a match of at least eight characters but never includes a current password or OTP', () => {
  assert.equal(documentPasswordPayload('short', 'short', true, 'ignored', false), null);
  assert.match(validateDocumentPassword('fictional-pass', 'different', true, '').confirmation, /match/);
  const payload = documentPasswordPayload('fictional-pass', 'fictional-pass', true, 'ignored', false);
  assert.equal(payload.currentPasswordOrOtp, null);
  assert.equal(payload.reprotectExistingDocuments, true);
  assert.equal(payload.password, payload.confirmPassword);
});

test('existing reset keeps its credential and protection choice', () => {
  assert.equal(documentPasswordPayload('fictional-pass', 'fictional-pass', false, ' ', false), null);
  const payload = documentPasswordPayload('fictional-pass', 'fictional-pass', false, ' example-code ', false);
  assert.equal(payload.currentPasswordOrOtp, 'example-code');
  assert.equal(payload.reprotectExistingDocuments, false);
});
