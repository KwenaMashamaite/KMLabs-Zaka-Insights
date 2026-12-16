import assert from 'node:assert/strict';
import test from 'node:test';
import { confirmedAccountDeletion } from '../src/features/auth/services/accountDeletion.ts';
import { finishDeletedAccount } from '../src/features/auth/services/authCleanup.ts';

test('only an explicit acknowledged API response allows account cleanup', () => {
  assert.equal(confirmedAccountDeletion('{"success":true}'), true);
  for (const response of ['', '<html>', '{}', '{"success":false}', '{"success":"true"}']) {
    assert.equal(confirmedAccountDeletion(response), false);
  }
});

test('verified deletion attempts to clear both local credential stores even if one fails', async () => {
  const visited = [];
  assert.equal(await finishDeletedAccount(async () => { visited.push('session'); throw new Error('fake'); }, async () => { visited.push('biometric'); }), false);
  assert.deepEqual(visited.sort(), ['biometric', 'session']);
});
