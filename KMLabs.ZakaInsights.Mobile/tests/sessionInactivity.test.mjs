import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import test from 'node:test';
import './support/typescript.mjs';
const { SessionRenewal } = await import('../src/features/auth/services/SessionRenewal.ts');
const { dueSessionEnd, hasUsableRefreshSession, sessionDeadlines } = await import('../src/features/auth/services/sessionInactivity.ts');

const start = Date.parse('2026-12-16T10:00:00Z');
const at = (ms) => new Date(start + ms).toISOString();
const profile = { id: 'account', name: 'A', surname: 'B', email: 'person@example.invalid', emailVerified: true };
const initial = { accessToken: 'first', expiresAt: at(120_000), refreshToken: 'refresh-a',
  refreshExpiresAt: at(3_600_000), lastInteractionAt: start, profile };
const rotated = { accessToken: 'second', expiresAt: at(240_000), refreshToken: 'refresh-b', refreshExpiresAt: at(3_600_000), profile };
const pending = () => {
  let resolve;
  const promise = new Promise((done) => { resolve = done; });
  return { promise, resolve };
};

function setup(seconds, options = {}) {
  let now = options.now ?? start;
  const ended = [];
  const saved = [];
  let calls = 0;
  const renewal = new SessionRenewal({
    refresh: async () => { calls += 1; return options.refresh ? await options.refresh() : rotated; },
    save: async (value) => { saved.push(value); await options.save?.(value); },
    onExpired: (reason, session) => ended.push([reason, session.refreshToken]),
    now: () => now,
    canStartRenewal: options.canStartRenewal,
  });
  renewal.setInactivityTimeout(seconds);
  renewal.replace(options.session ?? initial);
  return { renewal, ended, saved, calls: () => calls, advance: (ms) => { now = start + ms; } };
}

test('30 and 60 seconds sign out at the exact idle boundary with no network activity', () => {
  for (const seconds of [30, 60]) {
    const { renewal, advance, calls, ended } = setup(seconds);
    advance(seconds * 1_000 - 1);
    assert.equal(renewal.enforceDeadline(), undefined);
    advance(seconds * 1_000);
    assert.equal(renewal.enforceDeadline(), 'inactivity');
    assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
    assert.equal(calls(), 0);
    assert.equal(renewal.current(), null);
  }
});

test('30, 60 and 120 seconds also renew an expiring access token when the user is still active', async () => {
  for (const seconds of [30, 60, 120]) {
    const { renewal, advance, calls, ended } = setup(seconds);
    for (let elapsed = 10_000; elapsed <= 110_000; elapsed += 10_000) {
      advance(elapsed);
      renewal.recordInteraction();
    }
    advance(120_000);
    assert.equal(await renewal.access('first'), 'second');
    assert.equal(renewal.current().lastInteractionAt, start + 110_000);
    assert.equal(calls(), 1);
    assert.deepEqual(ended, []);
    advance(110_000 + seconds * 1_000);
    assert.equal(renewal.enforceDeadline(), 'inactivity');
  }
});

test('when access and inactivity expire together in the default setting, sign out rather than renew', () => {
  const { renewal, advance, calls, ended } = setup(120);
  advance(120_000);
  assert.equal(renewal.enforceDeadline(), 'inactivity');
  assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
  assert.equal(calls(), 0);
});

test('a genuine 401 can renew access with every active timeout setting', async () => {
  for (const seconds of [30, 60, 120, 300, 420, 600]) {
    const { renewal, calls, ended, advance } = setup(seconds);
    advance(20_000);
    assert.equal(await renewal.access('first'), 'first');
    assert.equal(await renewal.access('first', 'first'), 'second');
    assert.deepEqual(ended, []);
    assert.equal(calls(), 1);
  }
});

test('5, 7 and 10-minute choices renew expiring access while the same inactivity clock keeps running', async () => {
  for (const seconds of [300, 420, 600]) {
    const { renewal, advance, calls, saved, ended } = setup(seconds);
    assert.equal(renewal.deadlines().renewAt, start + 120_000);
    advance(120_000);
    assert.equal(await renewal.access('first'), 'second');
    assert.equal(renewal.current().lastInteractionAt, start);
    assert.equal(saved.at(-1).lastInteractionAt, start);
    advance(seconds * 1_000);
    assert.equal(renewal.enforceDeadline(), 'inactivity');
    assert.deepEqual(ended, [['inactivity', 'refresh-b']]);
    assert.equal(calls(), 1);
  }
});

test('polls and foreground clock checks are not input and do not reset inactivity', async () => {
  const { renewal, advance, calls, ended } = setup(300);
  for (const time of [10_000, 20_000, 30_000, 80_000]) {
    advance(time);
    assert.equal(renewal.enforceDeadline(), undefined);
    assert.equal(await renewal.access('first'), 'first');
  }
  assert.equal(renewal.current().lastInteractionAt, start);
  advance(300_000);
  await assert.rejects(renewal.access('first'), { kind: 'sessionExpired' });
  assert.equal(calls(), 0);
  assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
});

test('restart uses persisted interaction, not boot time, and legacy untimed sessions cannot auto-restore', () => {
  for (const seconds of [30, 60, 120, 300, 420, 600]) {
    assert.equal(dueSessionEnd(initial, seconds, start + seconds * 1_000), 'inactivity');
    assert.equal(dueSessionEnd({ ...initial, lastInteractionAt: undefined }, seconds, start + 1), 'sessionEnded');
  }
});

test('a genuine interaction extends a live idle window and cannot resurrect an already idle session', () => {
  const { renewal, advance, ended } = setup(30);
  advance(29_999);
  renewal.recordInteraction();
  assert.equal(renewal.deadlines().endAt, start + 59_999);
  advance(59_999);
  renewal.recordInteraction();
  assert.equal(renewal.current(), null);
  assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
});

test('a late renewal cannot restore the session or write rotated credentials after inactivity', async () => {
  const server = pending();
  const { renewal, advance, calls, ended, saved } = setup(300, { refresh: () => server.promise });
  advance(120_000);
  const refreshing = renewal.access('first');
  assert.equal(calls(), 1);
  advance(300_000);
  server.resolve(rotated);
  await assert.rejects(refreshing, { kind: 'sessionExpired' });
  assert.equal(renewal.current(), null);
  assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
  assert.deepEqual(saved, []);
});

test('reducing the timeout across the elapsed idle time blocks an outstanding renewal', async () => {
  const server = pending();
  const { renewal, advance, calls, ended, saved } = setup(300, { refresh: () => server.promise });
  advance(95_000);
  const refreshing = renewal.access('first');
  assert.equal(calls(), 1);
  renewal.setInactivityTimeout(60);
  server.resolve(rotated);
  await assert.rejects(refreshing, { kind: 'sessionExpired' });
  assert.equal(renewal.current(), null);
  assert.deepEqual(ended, [['inactivity', 'refresh-a']]);
  assert.deepEqual(saved, []);
});

test('shortening the duration during live activity does not disable an outstanding renewal', async () => {
  const server = pending();
  const { renewal, advance, ended } = setup(300, { refresh: () => server.promise });
  advance(95_000);
  renewal.recordInteraction();
  const refreshing = renewal.access('first');
  renewal.setInactivityTimeout(30);
  server.resolve(rotated);
  assert.equal(await refreshing, 'second');
  assert.deepEqual(ended, []);
});

test('background requests do not start renewal; foreground can renew only within persisted idle limits', async () => {
  let foreground = false;
  const { renewal, advance, calls, ended } = setup(60, {
    canStartRenewal: () => foreground,
    session: { ...initial, lastInteractionAt: start + 80_000 },
    now: start + 90_000,
  });
  assert.equal(await renewal.access('first'), 'first');
  assert.equal(calls(), 0);
  advance(120_000);
  await assert.rejects(renewal.access('first'), { kind: 'cancelled' });
  assert.equal(calls(), 0);
  foreground = true;
  assert.equal(await renewal.access('first'), 'second');
  assert.equal(calls(), 1);
  assert.equal(renewal.current().lastInteractionAt, start + 80_000);
  assert.deepEqual(ended, []);
});

test('concurrent genuine touches and rotation persist the exact newest interaction, not the server response timestamp', async () => {
  const firstWrite = pending();
  const server = pending();
  let writes = 0;
  const { renewal, advance, saved } = setup(420, {
    refresh: () => server.promise,
    save: () => (++writes === 1 ? firstWrite.promise : Promise.resolve()),
  });
  advance(95_000);
  renewal.recordInteraction();
  const refreshing = renewal.access('first');
  advance(99_999);
  renewal.recordInteraction();
  firstWrite.resolve();
  server.resolve({ ...rotated, lastInteractionAt: start });
  assert.equal(await refreshing, 'second');
  assert.equal(renewal.current().lastInteractionAt, start + 99_999);
  assert.equal(saved.at(-1).lastInteractionAt, start + 99_999);
  assert.equal(saved.at(-1).refreshToken, 'refresh-b');
});

test('preflight gates the biometric route without an inactivity notice hiding the prompt', async () => {
  const files = (path) => readFile(new URL('../src/' + path, import.meta.url), 'utf8');
  const [startup, store, navigator, login] = await Promise.all([
    files('features/auth/viewmodels/useAuthStartupViewModel.ts'),
    files('features/auth/services/AuthTokenStore.ts'),
    files('features/auth/presentation/AuthNavigator.tsx'),
    files('features/auth/presentation/screens/LoginView.tsx'),
  ]);
  assert.ok(startup.indexOf('await prepareStartup()') < startup.indexOf('await resolveAuthStartup'));
  assert.match(store, /JSON\.stringify\(\{ ended: reason \}\)/);
  assert.match(navigator, /if \(startupViewModel.phase === 'biometric'\)/);
  assert.doesNotMatch(login, /signInWithBiometrics/);
});

test('signed-in root records deliberate touch and typed input without taking responder ownership', async () => {
  const files = (path) => readFile(new URL('../src/' + path, import.meta.url), 'utf8');
  const [root, text, modal] = await Promise.all([
    files('application/navigation/RootNavigator.tsx'), files('shared/components/TextField.tsx'),
    files('shared/components/BottomSheet.tsx'),
  ]);
  assert.match(root, /onStartShouldSetResponderCapture=\{\(\) => \{ authSessionViewModel.recordInteraction\(\); return false; \}\}/);
  assert.match(text, /onInteraction=\{recordInteraction\}/);
  assert.match(modal, /onInteraction=\{recordInteraction\}/);
  const require = createRequire(import.meta.url);
  const packageRoot = dirname(require.resolve('kmlabs.components.reactnative'));
  const frame = await readFile(join(packageRoot, 'shared/components/SheetFrame.js'), 'utf8');
  assert.match(frame, /onStartShouldSetResponderCapture:[^\n]*onInteraction\(\); return false;/);
});

test('legacy or backward wall-clock records fail safely instead of adding time', () => {
  const skewed = { ...initial, lastInteractionAt: start + 100_000 };
  assert.equal(sessionDeadlines(skewed, 600, start).endAt, start);
  assert.equal(dueSessionEnd(skewed, 600, start), 'sessionEnded');
});

test('an expired access token does not affect locally usable refresh eligibility', () => {
  assert.equal(hasUsableRefreshSession(initial, start + 120_001), true);
  assert.equal(hasUsableRefreshSession(initial, start + 3_600_000), false);
  assert.equal(hasUsableRefreshSession({ ...initial, refreshToken: undefined }, start), false);
  assert.equal(hasUsableRefreshSession(null, start), false);
});

test('a rotation already in flight at the inactivity lock can be retained without unlocking API requests', async () => {
  const server = pending();
  let now = start + 95_000;
  let recovery;
  const renewal = new SessionRenewal({
    refresh: () => server.promise,
    save: async () => assert.fail('no unlocked session may be saved'),
    onExpired: (reason, _session, pendingRotation) => {
      assert.equal(reason, 'inactivity');
      recovery = pendingRotation;
    },
    now: () => now,
  });
  renewal.setInactivityTimeout(120);
  renewal.replace(initial);
  const access = renewal.access('first');
  const rejected = assert.rejects(access, { kind: 'sessionExpired' });
  now = start + 120_000;
  assert.equal(renewal.enforceDeadline(), 'inactivity');
  assert.equal(renewal.current(), null);
  await assert.rejects(renewal.access('first'), { kind: 'cancelled' });
  server.resolve(rotated);
  await rejected;
  assert.equal((await recovery).refreshToken, 'refresh-b');
  assert.equal(renewal.current(), null);
});

test('a definitive in-flight refresh rejection at the idle boundary is terminal', async () => {
  const server = pending();
  const { renewal, advance, ended } = setup(120, { refresh: () => server.promise });
  advance(95_000);
  const refreshing = renewal.access('first');
  const rejected = assert.rejects(refreshing, { kind: 'sessionExpired' });
  advance(120_000);
  server.resolve(Promise.reject({ statusCode: 401 }));
  await rejected;
  assert.deepEqual(ended, [['sessionEnded', 'refresh-a']]);
  assert.equal(renewal.current(), null);
});
