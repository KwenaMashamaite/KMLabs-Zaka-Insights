import assert from 'node:assert/strict';
import test from 'node:test';
import { chatAttachmentType, maximumChatImageBytes } from '../src/features/chat/viewmodels/chatAttachments.ts';
import { FinancialConversation } from '../src/features/chat/viewmodels/FinancialConversation.ts';

test('image signature, declared MIME and the size limit must all match', () => {
  const png = new Uint8Array([137, 80, 78, 71, 13, 10, 26, 10]);
  assert.equal(chatAttachmentType(png, 'image/png'), 'image/png');
  assert.equal(chatAttachmentType(png, 'image/jpeg'), undefined);
  assert.equal(chatAttachmentType(new Uint8Array([82, 73, 70, 70]), 'image/webp'), undefined);
  const huge = new Uint8Array(maximumChatImageBytes + 1); huge.set(png);
  assert.equal(chatAttachmentType(huge), undefined);
});

test('images-only turns retry the same attachment, then retain only its name on success', async () => {
  const calls = [];
  const chat = new FinancialConversation(async (message, session, signal, images) => {
    calls.push({ message, images });
    if (calls.length === 1) throw new Error('test');
    return { sessionId: 'test', response: { summary: 'ok' } };
  });
  const image = { fileName: 'test.png', mediaType: 'image/png', data: 'test' };
  await chat.submit('', [image]);
  await chat.retry();
  assert.deepEqual(calls, [{ message: '', images: [image] }, { message: '', images: [image] }]);
  assert.equal(chat.snapshot().length, 1);
  assert.equal(chat.snapshot()[0].images, undefined);
  assert.deepEqual(chat.snapshot()[0].imageNames, ['test.png']);
});

test('sent images can be previewed temporarily without retaining upload state', async () => {
  const chat = new FinancialConversation(async () => ({ sessionId: 'demo', response: { summary: 'Reply' } }));
  const photo = { fileName: 'test.png', mediaType: 'image/png', data: 'test' };
  await chat.submit('see image', [photo]);
  assert.deepEqual(chat.snapshot()[0].previewImages, [photo]);
  assert.equal(chat.snapshot()[0].images, undefined);
  chat.clearSentPreviews();
  assert.equal(chat.snapshot()[0].previewImages, undefined);
  assert.deepEqual(chat.snapshot()[0].imageNames, ['test.png']);
});

test('clipboard input must contain a valid image data URI under the size limit', async () => {
  const { clipboardChatAttachment } = await import('../src/features/chat/viewmodels/chatAttachments.ts');
  const pngHeader = 'iVBORw0KGgo=';
  assert.deepEqual(clipboardChatAttachment('data:image/png;base64,' + pngHeader),
    { fileName: 'Pasted image.png', mediaType: 'image/png', data: pngHeader });
  assert.equal(clipboardChatAttachment('data:image/jpeg;base64,' + pngHeader), undefined);
  assert.equal(clipboardChatAttachment('some clipboard text'), undefined);
  assert.equal(clipboardChatAttachment('data:image/png;base64,' + 'A'.repeat(5600000)), undefined);
});
