import assert from 'node:assert/strict';
import test from 'node:test';
import { withUploadLease } from '../src/features/uploads/services/uploadLease.ts';

test('foreground execution covers the full batch including awaited requests', async () => {
  const events = [];
  const lease = { start: () => events.push('start'), stop: () => events.push('stop') };
  const controller = new AbortController();
  const result = await withUploadLease(lease, controller.signal, async (signal) => {
    assert.equal(signal, controller.signal);
    events.push('file 1');
    await Promise.resolve();
    events.push('file 2');
    assert.deepEqual(events, ['start', 'file 1', 'file 2']);
    return 'confirmed';
  });
  assert.equal(result, 'confirmed');
  assert.deepEqual(events, ['start', 'file 1', 'file 2', 'stop']);
});

test('authorization cancellation releases immediately and never releases a second time', async () => {
  const controller = new AbortController();
  let stopped = 0;
  await withUploadLease({ start() {}, stop() { stopped++; } }, controller.signal, async () => {
    controller.abort();
    assert.equal(stopped, 1);
  });
  assert.equal(stopped, 1);
});

test('start failure never submits and operation failure releases without replay', async () => {
  let submitted = 0;
  let stopped = 0;
  const signal = new AbortController().signal;
  await assert.rejects(withUploadLease({ start() { throw Error('unavailable'); }, stop() {} }, signal,
    async () => { submitted++; }), /unavailable/);
  await assert.rejects(withUploadLease({ start() {}, stop() { stopped++; } }, signal,
    async () => { submitted++; throw Error('unconfirmed'); }), /unconfirmed/);
  assert.equal(submitted, 1);
  assert.equal(stopped, 1);
});

test('pre-aborted and non-Android batches preserve cancellation and request behavior', async () => {
  const controller = new AbortController();
  controller.abort();
  await assert.rejects(withUploadLease({ start() { assert.fail('lease started'); }, stop() {} },
    controller.signal, async () => assert.fail('operation started')));
  assert.equal(await withUploadLease(null, new AbortController().signal, async () => 42), 42);
});
