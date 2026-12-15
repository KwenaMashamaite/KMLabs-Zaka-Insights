import assert from 'node:assert/strict';
import test from 'node:test';
import { profileUpdate } from '../src/features/auth/viewmodels/profileDraft.ts';

test('profile updates trim required names without ever submitting email or other identity fields', () => {
  const draft = { name: '  Test ', surname: ' Person ', email: 'original@example.invalid', role: 'admin' };
  assert.deepEqual(profileUpdate(draft), { name: 'Test', surname: 'Person' });
  assert.equal(profileUpdate({ ...draft, name: ' ' }), undefined);
  assert.equal(profileUpdate({ ...draft, surname: ' ' }), undefined);
  assert.equal(draft.email, 'original@example.invalid');
});
