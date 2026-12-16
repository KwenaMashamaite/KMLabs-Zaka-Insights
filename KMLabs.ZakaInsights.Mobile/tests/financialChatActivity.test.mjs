import assert from 'node:assert/strict';
import test from 'node:test';
import { FinancialConversation } from '../src/features/chat/viewmodels/FinancialConversation.ts';
import { financialChatActivityLabel } from '../src/features/chat/models/chatActivity.ts';

test('only known activity codes have display labels', () => {
  assert.equal(financialChatActivityLabel('checkingBudgets'), 'Checking budget data…');
  for (const value of ['private account 123', '__proto__', 'constructor', null, {}]) {
    assert.equal(financialChatActivityLabel(value), undefined);
  }
});

test('late progress and completion from a stopped request cannot replace an explicit retry', async () => {
  const sends = [];
  const conversation = new FinancialConversation((message, session, signal, images, activity) =>
    new Promise((resolve, reject) => sends.push({ message, signal, images, activity, resolve, reject })));
  const image = { mediaType: 'image/png', data: 'unit-test', fileName: 'test.png' };
  const first = conversation.submit('', [image]);
  sends[0].activity('Checking budget data…');
  assert.equal(conversation.snapshot()[0].activityText, 'Checking budget data…');
  conversation.stop();
  assert.equal(sends[0].signal.aborted, true);
  const retry = conversation.retry();
  sends[0].activity('Stale update');
  sends[0].resolve({ sessionId: 'old', response: { summary: 'Stale reply' } });
  await first;
  assert.equal(conversation.snapshot()[0].activityText, undefined);
  sends[1].activity('Preparing your answer…');
  sends[1].resolve({ sessionId: 'new', response: { summary: 'Current reply', relatedPage: { page: 'budgets' } } });
  await retry;
  assert.equal(conversation.snapshot().length, 1);
  assert.equal(conversation.snapshot()[0].response.summary, 'Current reply');
  assert.deepEqual(conversation.snapshot()[0].response.relatedPage, { page: 'budgets' });
  assert.deepEqual(sends[1].images, [image]);
});
