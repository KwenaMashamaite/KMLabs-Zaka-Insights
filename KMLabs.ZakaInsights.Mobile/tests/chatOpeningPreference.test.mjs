import assert from 'node:assert/strict';
import test from 'node:test';
import { resolveFinancialChatOpening } from '../src/features/chat/viewmodels/resolveFinancialChatOpening.ts';

const retained = [{ sessionId: 'latest' }, { sessionId: 'older' }];
const chat = { title: 'Most recent', sessionId: 'latest', messages: [] };
function client({ mode = 'last', persistentHistoryEnabled = true, sessions = retained, open } = {}) {
  return {
    getChatOpeningPreference: async () => ({ mode, persistentHistoryEnabled }),
    listSaved: async () => ({ enabled: persistentHistoryEnabled, sessions }),
    openSaved: open ?? (async (id) => ({ ...chat, sessionId: id })),
  };
}

test('existing accounts keep default opening and explicitly selected new chat does not load history', async () => {
  assert.deepEqual(await resolveFinancialChatOpening(client({ mode: 'default' }), new AbortController().signal, () => true),
    { type: 'preserve' });
  assert.deepEqual(await resolveFinancialChatOpening(client({ mode: 'new' }), new AbortController().signal, () => true),
    { type: 'new' });
});

test('last chat opens only the newest returned owned session', async () => {
  const requested = [];
  const result = await resolveFinancialChatOpening(client({ open: async (id) => { requested.push(id); return chat; } }),
    new AbortController().signal, () => true);
  assert.deepEqual(requested, ['latest']);
  assert.deepEqual(result, { type: 'last', chat });
});

test('disabled, expired and absent retained chats fall back to a new conversation', async () => {
  const controller = new AbortController();
  for (const candidate of [
    client({ persistentHistoryEnabled: false }), client({ sessions: [] }),
    client({ open: async () => { throw Object.assign(new Error('expired'), { statusCode: 404 }); } }),
  ]) {
    assert.deepEqual(await resolveFinancialChatOpening(candidate, controller.signal, () => true), { type: 'new' });
  }
});

test('explicit selection or a cancelled operation prevents applying stale startup history', async () => {
  let current = true;
  const controller = new AbortController();
  const opened = client({ open: async () => { current = false; return chat; } });
  assert.deepEqual(await resolveFinancialChatOpening(opened, controller.signal, () => current), { type: 'preserve' });
  controller.abort();
  assert.deepEqual(await resolveFinancialChatOpening(opened, controller.signal, () => true), { type: 'preserve' });
});

test('transient failure is recoverable and does not masquerade as no history', async () => {
  const failure = client({ open: async () => { throw new Error('connection unavailable'); } });
  assert.deepEqual(await resolveFinancialChatOpening(failure, new AbortController().signal, () => true), { type: 'error' });
});

test('inactivity restores the exact owned saved chat instead of the opening preference or newest conversation', async () => {
  const signal = new AbortController().signal;
  const calls = [];
  const selected = await resolveFinancialChatOpening({
    getChatOpeningPreference: async () => { throw new Error('Should not use startup preference'); },
    listSaved: async () => { throw new Error('Should not select the newest chat'); },
    openSaved: async (id) => { calls.push(id); return { sessionId: id }; },
  }, signal, () => true, 'previous-chat');
  assert.deepEqual(calls, ['previous-chat']);
  assert.deepEqual(selected, { type: 'last', chat: { sessionId: 'previous-chat' } });

  const rejected = { openSaved: async () => { throw { statusCode: 404 }; } };
  assert.deepEqual(await resolveFinancialChatOpening(rejected, signal, () => true, 'deleted'), { type: 'new' });
  assert.deepEqual(await resolveFinancialChatOpening(rejected, signal, () => true, null), { type: 'new' });
});
