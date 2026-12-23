import assert from 'node:assert/strict';
import test from 'node:test';
import { FinancialConversation } from './support/financialConversation.mjs';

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

test('a definitive failure does not block a fresh message in the same confirmed chat', async () => {
  const sent = [];
  const conversation = new FinancialConversation(async (message, session) => {
    sent.push([message, session]);
    if (message === 'Failed') throw { statusCode: 400 };
    return turnReply(message);
  }, async () => { throw new Error('Definitive failures need no reconciliation'); });
  await conversation.submit('First');
  await conversation.submit('Failed');
  assert.equal(conversation.needsReconciliation(), false);
  assert.equal(conversation.canSubmit(), true);
  await conversation.submit('Different question');
  assert.deepEqual(sent, [['First', null], ['Failed', 'owned-session'], ['Different question', 'owned-session']]);
  assert.deepEqual(conversation.snapshot().map(t => t.state), ['answered', 'failed', 'answered']);
});

test('continuing an unconfirmed request retains history and session, never resends it, and leaves queued requests paused', async () => {
  const sent = [];
  let fail;
  const conversation = new FinancialConversation(async (message, session) => {
    sent.push([message, session]);
    if (message === 'Unconfirmed') return new Promise((_, reject) => { fail = reject; });
    return turnReply(message);
  }, async () => ({ state: 'unknown' }));
  await conversation.submit('First');
  const run = conversation.submit('Unconfirmed');
  await conversation.submit('Queued earlier');
  fail({ statusCode: 500 });
  await run;
  assert.equal(conversation.canSubmit(), false);
  assert.equal(await conversation.submit('Blocked'), false);
  assert.equal(conversation.continueAfterUnconfirmed(), true);
  assert.equal(conversation.continueAfterUnconfirmed(), false);
  assert.equal(conversation.needsReconciliation(), false);
  assert.equal(conversation.snapshot().at(-1).state, 'unconfirmed');
  assert.equal(conversation.snapshot().at(-1).writeRetryBlocked, true);
  await conversation.retry();
  assert.equal(conversation.edit(), undefined);
  await conversation.submit('Fresh question');
  assert.deepEqual(sent, [['First', null], ['Unconfirmed', 'owned-session'], ['Fresh question', 'owned-session']]);
  assert.equal(conversation.pendingSnapshot()[0].message, 'Queued earlier');
  conversation.resumePending();
  await tick();
  assert.deepEqual(sent.at(-1), ['Queued earlier', 'owned-session']);
});

test('continuing during an unresolved status check ignores its late outcome', async () => {
  let status;
  const sent = [];
  const conversation = new FinancialConversation(async (message, session, signal) => {
    sent.push([message, session]);
    if (message === 'Failed') throw { statusCode: 500 };
    return turnReply(message);
  }, () => new Promise(resolve => { status = resolve; }));
  await conversation.submit('First');
  await conversation.submit('Failed');
  conversation.stop();
  await tick();
  assert.equal(conversation.continueAfterUnconfirmed(), true);
  await conversation.submit('New message');
  status({ state: 'completed', reply: turnReply('Late status', 'other-session') });
  await tick();
  assert.equal(conversation.activeSessionId(), 'owned-session');
  assert.equal(conversation.snapshot().at(-1).response.summary, 'New message');
  assert.equal(conversation.snapshot()[1].state, 'unconfirmed');
  assert.equal(sent.length, 3);
});

test('confirmed failed status unlocks the same chat without retry or edit', async () => {
  const sent = [];
  const conversation = new FinancialConversation(async (message, session) => {
    sent.push([message, session]);
    if (message === 'Failed') throw { statusCode: 500 };
    return turnReply(message);
  }, async () => ({ state: 'failed', sessionId: 'owned-session' }));
  await conversation.submit('First');
  await conversation.submit('Failed');
  conversation.stop();
  await tick();
  assert.equal(conversation.needsReconciliation(), false);
  assert.equal(conversation.snapshot().at(-1).state, 'failed');
  await conversation.submit('Carry on');
  assert.deepEqual(sent.at(-1), ['Carry on', 'owned-session']);
});
