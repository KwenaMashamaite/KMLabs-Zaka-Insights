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

const turnReply = (summary, sessionId = 'owned-session') => ({ sessionId, response: { summary } });
const tick = () => new Promise(resolve => setImmediate(resolve));

test('Queue preserves order, skips removed messages and forwards the same session and attachments', async () => {
  let release;
  const sent = [];
  const attachment = { fileName: 'report.png', mediaType: 'image/png', data: 'YQ==' };
  const conversation = new FinancialConversation((message, session, signal, images) => {
    sent.push([message, session, images?.[0]?.fileName]);
    if (message === 'First') return new Promise(resolve => { release = resolve; });
    return Promise.resolve(turnReply(message));
  });
  const first = conversation.submit('First');
  await conversation.submit('Remove me');
  await conversation.submit('With file', [attachment]);
  await conversation.submit('Last');
  conversation.removePending(conversation.pendingSnapshot()[0].id);
  assert.deepEqual(conversation.pendingSnapshot().map(turn => turn.message), ['With file', 'Last']);
  release(turnReply('First reply'));
  await first;
  await tick();
  assert.deepEqual(sent, [['First', null, undefined], ['With file', 'owned-session', 'report.png'], ['Last', 'owned-session', undefined]]);
  assert.equal(conversation.pendingSnapshot().length, 0);
});

test('Send immediately waits for settlement, preserves a newly allocated session and ignores a late reply', async () => {
  let endOld, settle, oldKey;
  const sent = [];
  const conversation = new FinancialConversation((message, session, signal, images, activity, id) => {
    sent.push([message, session]);
    if (message === 'Old') {
      oldKey = id;
      return new Promise(resolve => { endOld = resolve; });
    }
    return Promise.resolve(turnReply(message, session));
  }, (id) => {
    assert.equal(id, oldKey);
    return new Promise(resolve => { settle = resolve; });
  });
  conversation.followUpMode('immediate');
  const first = conversation.submit('Old');
  const followup = conversation.submit('Replacement');
  await tick();
  assert.equal(sent.length, 1);
  settle({ state: 'interrupted', sessionId: 'owned-session' });
  await followup;
  endOld(turnReply('Late reply'));
  await first;
  await tick();
  assert.deepEqual(sent, [['Old', null], ['Replacement', 'owned-session']]);
  assert.deepEqual(conversation.snapshot().map(turn => turn.state), ['interrupted', 'answered']);
  assert.equal(conversation.snapshot()[1].response.summary, 'Replacement');
});

test('An unknown write prevents replay and pauses dispatch until the user resumes the queue', async () => {
  let finish;
  const sent = [];
  const conversation = new FinancialConversation((message) => {
    sent.push(message);
    if (message === 'Prior') return new Promise(resolve => { finish = resolve; });
    return Promise.resolve(turnReply(message));
  }, async () => ({ state: 'interrupted', sessionId: 'owned-session', writeOutcomeUnknown: true }));
  conversation.followUpMode('immediate');
  const first = conversation.submit('Prior');
  await conversation.submit('Later');
  assert.deepEqual(sent, ['Prior']);
  assert.equal(conversation.snapshot()[0].writeRetryBlocked, true);
  await conversation.retry();
  assert.deepEqual(sent, ['Prior']);
  conversation.resumePending();
  finish(turnReply('Late reply'));
  await first;
  await tick();
  assert.deepEqual(sent, ['Prior', 'Later']);
});
