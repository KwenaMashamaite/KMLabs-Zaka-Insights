import assert from 'node:assert/strict';
import test from 'node:test';
import { FinancialConversation } from '../src/features/chat/viewmodels/FinancialConversation.ts';

test('retry updates the original prompt in place and preserves the last confirmed session', async () => {
  const calls = [];
  const conversation = new FinancialConversation(async (message, sessionId) => {
    calls.push([message, sessionId]);
    if (calls.length === 2) throw { statusCode: 0 };
    return { sessionId: 'opaque-session', response: { summary: 'Real response' } };
  });
  await conversation.submit('First');
  await conversation.submit('Second');
  const pending = conversation.snapshot()[1];
  assert.equal(pending.state, 'failed');
  await conversation.retry();
  assert.deepEqual(calls, [['First', null], ['Second', 'opaque-session'], ['Second', 'opaque-session']]);
  assert.equal(conversation.snapshot().length, 2);
  assert.equal(conversation.snapshot()[1].id, pending.id);
  assert.equal(conversation.snapshot()[1].state, 'answered');
});

test('Stop cancels the current request locally, ignores late results and lets the user restore the original draft', async () => {
  let finish, forwarded;
  const conversation = new FinancialConversation((message, sessionId, signal) => {
    forwarded = signal;
    return new Promise((resolve) => { finish = resolve; });
  });
  const flight = conversation.submit('Original');
  await conversation.submit('Do not add');
  conversation.stop();
  assert.equal(forwarded.aborted, true);
  finish({ sessionId: 'late', response: { summary: 'Do not append' } });
  await flight;
  assert.equal(conversation.snapshot().length, 1);
  assert.equal(conversation.snapshot()[0].state, 'stopped');
  assert.equal(conversation.edit(), 'Original');
  assert.deepEqual(conversation.snapshot(), []);
});
