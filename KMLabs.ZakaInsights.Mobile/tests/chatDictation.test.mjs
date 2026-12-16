import assert from 'node:assert/strict';
import test from 'node:test';
import { appendChatDictation, ChatPcmCapture } from '../src/features/chat/models/chatDictation.ts';

test('transcription appends to the latest draft without removing its formatting or sending it', () => {
  assert.equal(appendChatDictation('Existing draft\n', ' b '), 'Existing draft\nb');
  assert.equal(appendChatDictation('Existing draft', ' b '), 'Existing draft b');
  assert.equal(appendChatDictation('Existing draft', '  '), 'Existing draft');
});

test('capture validates hardware format, writes canonical WAV and resets for another recording', () => {
  const capture = new ChatPcmCapture(1);
  assert.equal(capture.toWave(), null);
  const frame = new Int16Array(4000);
  frame[0] = -123;
  const result = capture.push(frame.buffer, 16000, 1);
  assert.equal(result.seconds, 0.25);
  assert.ok(result.level > 0);
  const wave = capture.toWave();
  assert.equal(String.fromCharCode(...new Uint8Array(wave, 0, 4)), 'RIFF');
  assert.equal(new DataView(wave).getUint32(40, true), 8000);
  assert.equal(new DataView(wave).getInt16(44, true), -123);
  assert.throws(() => capture.push(frame.buffer, 44100, 1), /format changed/);
  capture.clear();
  assert.equal(capture.seconds, 0);
  assert.equal(capture.toWave(), null);
  assert.equal(capture.push(new Int16Array(16001).buffer, 16000, 1).full, true);
  assert.equal(capture.toWave().byteLength, 32044);
});
