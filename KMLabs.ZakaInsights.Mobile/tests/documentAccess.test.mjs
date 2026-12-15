import assert from 'node:assert/strict';
import test from 'node:test';
import { readProtectedDocument } from '../src/features/documents/services/documentAccess.ts';

test('protected reads require a verified password status, including after setup and after request failure', async () => {
  let kind = 'required';
  const signal = new AbortController().signal;
  let reads = 0;
  const status = { async getDocumentPasswordStatus(token) {
    assert.equal(token, signal);
    if (kind === 'offline') throw new Error('offline');
    return { isSet: kind === 'unknown' ? undefined : kind === 'ready' };
  } };
  const read = () => { reads++; return Promise.resolve('fixture'); };
  assert.deepEqual(await readProtectedDocument(status, signal, read), { kind: 'password' });
  kind = 'unknown';
  await assert.rejects(readProtectedDocument(status, signal, read), /could not be verified/);
  kind = 'offline';
  await assert.rejects(readProtectedDocument(status, signal, read), /offline/);
  assert.equal(reads, 0);
  kind = 'ready';
  assert.deepEqual(await readProtectedDocument(status, signal, read), { kind: 'ready', data: 'fixture' });
  assert.equal(reads, 1);
});

test('cancelling during security verification never opens the document', async () => {
  const control = new AbortController();
  const status = { async getDocumentPasswordStatus() { control.abort(); return { isSet: true }; } };
  await assert.rejects(readProtectedDocument(status, control.signal, () => assert.fail('must not read')), { name: 'AbortError' });
});
