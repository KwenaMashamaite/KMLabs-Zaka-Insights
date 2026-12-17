import assert from 'node:assert/strict';
import test from 'node:test';
import { classifyLoadFailure, LoadController } from '../src/shared/feedback/LoadController.ts';

function deferred() {
  let resolve;
  let reject;
  const promise = new Promise((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

test('first load and manual refresh have distinct activity and share overlapping requests', async () => {
  const pending = deferred();
  let calls = 0;
  const controller = new LoadController(async () => {
    calls += 1;
    return calls === 1 ? ['first'] : pending.promise;
  });
  const first = controller.activate();
  assert.equal(controller.getSnapshot().activity, 'initial');
  assert.equal(controller.refresh(), first);
  await first;
  assert.deepEqual(controller.getSnapshot().data, ['first']);

  const refresh = controller.refresh();
  assert.equal(controller.getSnapshot().activity, 'refresh');
  assert.equal(controller.refresh(), refresh);
  await Promise.resolve();
  assert.equal(calls, 2);
  pending.resolve(['second']);
  await refresh;
  assert.deepEqual(controller.getSnapshot(), { data: ['second'], failure: null, activity: 'idle' });
});

test('failed refresh retains successful empty data and passes it to the next attempt', async () => {
  const previous = [];
  let calls = 0;
  const controller = new LoadController(async (_signal, data) => {
    previous.push(data);
    calls += 1;
    if (calls === 2) {
      throw { statusCode: 0, message: 'private endpoint' };
    }
    return calls === 1 ? [] : ['recovered'];
  });
  await controller.activate();
  await controller.refresh();
  assert.deepEqual({ ...controller.getSnapshot(), failure: { kind: controller.getSnapshot().failure?.kind } }, { data: [], failure: { kind: 'network' }, activity: 'idle' });
  await controller.refresh();
  assert.deepEqual(previous, [undefined, [], []]);
  assert.deepEqual(controller.getSnapshot().data, ['recovered']);
  assert.equal(controller.getSnapshot().failure, null);
});

test('initial failure can be retried without treating it as cached data', async () => {
  let calls = 0;
  const controller = new LoadController(async () => {
    if (++calls === 1) {
      throw new Error('private server details');
    }
    return ['loaded'];
  });
  await controller.activate();
  assert.deepEqual({ ...controller.getSnapshot(), failure: { kind: controller.getSnapshot().failure?.kind } }, { data: undefined, failure: { kind: 'unexpected' }, activity: 'idle' });
  const retry = controller.refresh();
  assert.equal(controller.getSnapshot().activity, 'initial');
  await retry;
  assert.deepEqual(controller.getSnapshot().data, ['loaded']);
});

test('inactive views do not refresh and late responses cannot replace newer data', async () => {
  const old = deferred();
  let signal;
  let calls = 0;
  const controller = new LoadController(async (requestSignal) => {
    calls += 1;
    if (calls === 1) {
      signal = requestSignal;
      return old.promise;
    }
    return ['current'];
  });
  const first = controller.activate();
  await Promise.resolve();
  controller.deactivate();
  assert.equal(signal.aborted, true);
  await controller.refresh();
  assert.equal(calls, 1);
  await controller.activate();
  old.resolve(['stale']);
  await first;
  assert.deepEqual(controller.getSnapshot().data, ['current']);
});

test('focus revalidation preserves data and a manual gesture joins the same request', async () => {
  const pending = deferred();
  let calls = 0;
  const controller = new LoadController(async () => ++calls === 1 ? ['saved'] : pending.promise);
  await controller.activate();
  controller.deactivate();
  const revalidation = controller.activate();
  assert.equal(controller.getSnapshot().activity, 'revalidate');
  assert.deepEqual(controller.getSnapshot().data, ['saved']);
  assert.equal(controller.refresh(), revalidation);
  assert.equal(controller.getSnapshot().activity, 'refresh');
  pending.reject(new Error('unavailable'));
  await revalidation;
  assert.deepEqual({ ...controller.getSnapshot(), failure: { kind: controller.getSnapshot().failure?.kind } }, { data: ['saved'], failure: { kind: 'unexpected' }, activity: 'idle' });
});

test('failure classification distinguishes server, programming, transport and cancellation', () => {
  assert.equal(classifyLoadFailure(new TypeError('Network request failed')).kind, 'network');
  assert.equal(classifyLoadFailure(new TypeError('offline')).kind, 'unexpected');
  assert.equal(classifyLoadFailure({ statusCode: 0, message: 'private URL' }).kind, 'network');
  const failure = classifyLoadFailure({ statusCode: 500, message: 'private details' });
  assert.equal(failure.kind, 'server');
  assert.doesNotMatch(failure.message, /private/);
  assert.equal(classifyLoadFailure(null).kind, 'unexpected');
});

test('switching scope hides old data and ignores an aborted refresh', async () => {
  const old = deferred();
  const current = deferred();
  let calls = 0;
  let oldSignal;
  const controller = new LoadController(async (signal, previous) => {
    if (++calls === 1) return ['old period'];
    if (calls === 2) { oldSignal = signal; return old.promise; }
    assert.equal(previous, undefined);
    return current.promise;
  });
  await controller.activate();
  const refresh = controller.refresh();
  await Promise.resolve();
  const switchPeriod = controller.loadFresh();
  assert.equal(oldSignal.aborted, true);
  assert.deepEqual(controller.getSnapshot(), { data: undefined, failure: null, activity: 'initial' });
  old.resolve(['stale refresh']);
  await refresh;
  assert.equal(controller.getSnapshot().data, undefined);
  current.resolve(['new period']);
  await switchPeriod;
  assert.deepEqual(controller.getSnapshot(), { data: ['new period'], failure: null, activity: 'idle' });
});

test('failed scope change discards previous data and retries the new scope', async () => {
  let calls = 0;
  const controller = new LoadController(async () => {
    if (++calls === 2) throw { statusCode: 0 };
    return calls === 1 ? ['old period'] : ['new period'];
  });
  await controller.activate();
  await controller.loadFresh();
  assert.equal(controller.getSnapshot().data, undefined);
  assert.equal(controller.getSnapshot().failure.kind, 'network');
  const retry = controller.refresh();
  assert.equal(controller.getSnapshot().activity, 'initial');
  await retry;
  assert.deepEqual(controller.getSnapshot().data, ['new period']);
});
