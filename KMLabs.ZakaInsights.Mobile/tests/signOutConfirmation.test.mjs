import assert from 'node:assert/strict';
import test from 'node:test';
import { SignOutConfirmationController } from '../src/features/auth/viewmodels/SignOutConfirmationController.ts';
import { completeSignOut, runAuthCleanup } from '../src/features/auth/services/authCleanup.ts';

function deferred() {
  let resolve;
  let reject;
  const promise = new Promise((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

test('cancel leaves the session untouched and does not submit', async () => {
  let calls = 0;
  const controller = new SignOutConfirmationController(async () => { calls += 1; });
  controller.request();
  assert.equal(controller.getSnapshot(), 'confirm');
  controller.cancel();
  await controller.confirm();
  assert.equal(controller.getSnapshot(), 'closed');
  assert.equal(calls, 0);
});

test('duplicate confirms share one operation and busy cannot be dismissed', async () => {
  const operation = deferred();
  let calls = 0;
  const controller = new SignOutConfirmationController(() => {
    calls += 1;
    return operation.promise;
  });
  const phases = [];
  const unsubscribe = controller.subscribe(() => phases.push(controller.getSnapshot()));
  controller.request();
  const first = controller.confirm();
  const second = controller.confirm();
  controller.cancel();
  controller.request();
  assert.equal(first, second);
  assert.equal(controller.getSnapshot(), 'busy');
  await Promise.resolve();
  assert.equal(calls, 1);
  operation.resolve();
  await first;
  assert.equal(controller.getSnapshot(), 'closed');
  assert.deepEqual(phases, ['confirm', 'busy', 'closed']);
  unsubscribe();
});

test('failed sign-out remains retryable and does not expose the error', async () => {
  let calls = 0;
  const controller = new SignOutConfirmationController(async () => {
    calls += 1;
    if (calls === 1) {
      throw new Error('private storage details');
    }
  });
  controller.request();
  await controller.confirm();
  assert.equal(controller.getSnapshot(), 'error');
  await controller.confirm();
  assert.equal(controller.getSnapshot(), 'closed');
  assert.equal(calls, 2);
});

test('a synchronous failure can be cancelled after feedback', async () => {
  const controller = new SignOutConfirmationController(() => { throw new Error('failure'); });
  controller.request();
  await controller.confirm();
  assert.equal(controller.getSnapshot(), 'error');
  controller.cancel();
  assert.equal(controller.getSnapshot(), 'closed');
});

test('cleanup waits for every operation before reporting a failure', async () => {
  const pending = deferred();
  const failure = new Error('storage failed');
  let finished = false;
  const cleanup = runAuthCleanup([async () => { throw failure; }, () => pending.promise]);
  const observed = cleanup.then(() => { finished = true; }, (error) => {
    finished = true;
    assert.equal(error, failure);
  });
  await new Promise((resolve) => setImmediate(resolve));
  assert.equal(finished, false);
  pending.resolve();
  await observed;
  assert.equal(finished, true);
});

test('sign-out routes to authentication only after both cleanup operations succeed', async () => {
  const session = deferred();
  const biometrics = deferred();
  let route = 'Main';
  const cleanup = completeSignOut(() => session.promise, () => biometrics.promise, () => { route = 'Auth'; });
  session.resolve();
  await new Promise((resolve) => setImmediate(resolve));
  assert.equal(route, 'Main');
  biometrics.resolve();
  await cleanup;
  assert.equal(route, 'Auth');

  const failure = new Error('cleanup failed');
  route = 'Main';
  await assert.rejects(
    completeSignOut(async () => {}, async () => { throw failure; }, () => { route = 'Auth'; }),
    (error) => error === failure,
  );
  assert.equal(route, 'Main');
});