import assert from 'node:assert/strict';
import test from 'node:test';
import { chatRetentionPreferences } from '../src/features/settings/viewmodels/chatRetention.ts';

test('chat retention maps Never to keeping chats and locks when persistence is unavailable', () => {
  const keep = chatRetentionPreferences.fields[0].choices[0];
  assert.equal(keep.value, 0);
  assert.equal(keep.label, 'Until I delete it');
  assert.ok(keep.aliases.includes('Never'));
  assert.match(chatRetentionPreferences.locked({ persistentChatHistoryEnabled: false }), /doesn’t confirm deletion/);
  assert.equal(chatRetentionPreferences.locked({ persistentChatHistoryEnabled: true }), undefined);
});
