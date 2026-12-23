import assert from 'node:assert/strict';
import test from 'node:test';
import { mergeUploadOutcomes, parseUploadAcknowledgement, queueAfterUpload, retryableUploadFiles, runUploadBatch } from '../src/features/uploads/services/uploadBatch.ts';

const fixture = ['one', 'two', 'three'].map((uri) => ({ uri, name: 'same-name.pdf' }));
const statusError = (statusCode, message = 'Raw server details') => Object.assign(new Error(message), { statusCode });
const ok = { success: true, fileName: 'same-name.pdf', message: 'Raw confirmation' };

test('only explicit JSON acknowledgements count as success', () => {
  assert.equal(parseUploadAcknowledgement(''), null);
  assert.equal(parseUploadAcknowledgement('<html>Success</html>'), null);
  assert.equal(parseUploadAcknowledgement('{"success":"true"}'), null);
  assert.equal(parseUploadAcknowledgement('{"success":true}').success, true);
  assert.equal(parseUploadAcknowledgement('{"success":false}').success, false);
});

test('confirmed success and known failure both remain visible and only failed files stay queued', async () => {
  const progress = [];
  const outcomes = await runUploadBatch(fixture, new AbortController().signal, async (file) => {
    if (file.uri === 'two') throw statusError(400);
    return ok;
  }, (rows) => progress.push(rows));
  assert.deepEqual(outcomes.map(({ state }) => state), ['imported', 'failed', 'imported']);
  assert.deepEqual(queueAfterUpload(fixture, outcomes).map(({ uri }) => uri), ['two']);
  assert.ok(progress.some((rows) => rows.map(({ state }) => state).join(',') === 'imported,working,queued'));
  assert.ok(!outcomes.some(({ message }) => /raw/i.test(message)));
});

test('unconfirmed result preserves earlier success, stops new writes and never requeues the uncertain file', async () => {
  for (const status of [0, 200, 408, 429, 503]) {
    const sent = [];
    const outcomes = await runUploadBatch(fixture, new AbortController().signal, async ({ uri }) => {
      sent.push(uri);
      if (uri === 'two') throw statusError(status);
      return ok;
    }, () => {});
    assert.deepEqual(sent, ['one', 'two']);
    assert.deepEqual(outcomes.map(({ state }) => state), ['imported', 'uncertain', 'not-started']);
    assert.deepEqual(queueAfterUpload(fixture, outcomes).map(({ uri }) => uri), ['three']);
  }
});

test('an aborted request is uncertain only if sent; manual follow-up merges by URI and preserves other outcomes', async () => {
  const cancel = new AbortController();
  const outcomes = await runUploadBatch(fixture, cancel.signal, async ({ uri }) => {
    if (uri === 'two') { cancel.abort(); throw new DOMException('Cancelled', 'AbortError'); }
    return ok;
  }, () => {});
  const next = await runUploadBatch([fixture[2]], new AbortController().signal, async () => ok, () => {});
  assert.deepEqual(mergeUploadOutcomes(outcomes, next).map(({ state }) => state), ['imported', 'uncertain', 'imported']);
});

test('retry eligibility excludes successful, unconfirmed, missing and newly selected files', () => {
  const files = ['ok', 'failed', 'uncertain', 'not-started', 'new'].map(uri => ({ uri, name: uri + '.pdf' }));
  const states = ['imported', 'failed', 'uncertain', 'not-started'];
  const outcomes = files.slice(0,4).map((file, i) => ({ key: file.uri, fileName: file.name, state: states[i], message: '' }));
  outcomes.push({ key: 'missing', fileName: 'missing.pdf', state: 'failed', message: '' });
  assert.deepEqual(retryableUploadFiles(files, outcomes).map(({ uri }) => uri), ['failed', 'not-started']);
});
