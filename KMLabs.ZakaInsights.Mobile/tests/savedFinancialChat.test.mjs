import assert from 'node:assert/strict';
import test from 'node:test';
import { FinancialConversation } from '../src/features/chat/viewmodels/FinancialConversation.ts';
import { savedChatTitle, savedTranscriptTurns } from '../src/features/chat/viewmodels/savedFinancialChat.ts';

test('saved titles validate length and restored turns keep only image captions', () => {
  assert.equal(savedChatTitle('  '), undefined);
  assert.equal(savedChatTitle('a'.repeat(71)), undefined);
  assert.equal(savedChatTitle(' Budget review '), 'Budget review');
  const result = savedTranscriptTurns({ messages: [
    { isUser: true, text: '', images: [{ fileName: 'sample.png', data: 'not retained in the view' }] },
    { isUser: false, text: '', response: { summary: 'Reply' } },
  ] });
  assert.deepEqual(result, [{ id: 1, state: 'answered', message: '', imageNames: ['sample.png'], response: { summary: 'Reply' } }]);
});

test('resuming passes the verified stored session while a new chat resets only local state', async () => {
  const ids = [];
  const conversation = new FinancialConversation(async (_, id) => { ids.push(id); return { sessionId: 'demo', response: { summary: 'Reply' } }; });
  assert.ok(conversation.resume('owned-session', [{ id: 5, state: 'answered', message: 'Earlier' }]));
  await conversation.submit('Next question');
  assert.equal(conversation.snapshot().at(-1).id, 6);
  conversation.newChat();
  await conversation.submit('New topic');
  assert.deepEqual(ids, ['owned-session', null]);
});

test('reopening a saved chat keeps legacy, structured and assistant-only replies in order', () => {
  const turns = savedTranscriptTurns({ messages: [
    { isUser: false, text: '# Older context' },
    { isUser: true, text: 'Question' },
    { isUser: false, text: ' **Older reply** ' },
    { isUser: false, text: 'Second answer' },
    { isUser: false, text: ' ' },
    { isUser: false, text: 'fallback', response: { summary: 'Structured' } },
  ] });
  assert.deepEqual(turns.map(({ message, assistantOnly, legacyAssistantText, response }) => [message, assistantOnly, legacyAssistantText, response?.summary]), [
    ['', true, '# Older context', undefined], ['Question', undefined, ' **Older reply** ', undefined],
    ['', true, 'Second answer', undefined], ['', true, undefined, 'Structured'],
  ]);
});
