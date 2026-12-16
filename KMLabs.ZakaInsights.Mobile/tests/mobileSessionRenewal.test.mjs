import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import './support/typescript.mjs';
const { AppError } = await import('../src/shared/errors/AppError.ts');
const { SessionRenewal } = await import('../src/features/auth/services/SessionRenewal.ts');
const { withAuthenticatedRequest } = await import('../src/shared/http/withAuthenticatedRequest.ts');
const { completeBiometricSignIn } = await import('../src/features/auth/services/completeBiometricSignIn.ts');

const now = Date.parse('2026-12-16T10:00:00Z');
const date = (offset) => new Date(now + offset).toISOString();
const profile = { id: 'a', name: 'A', surname: 'B', email: 'test@example.invalid', emailVerified: true };
const stored = { lastInteractionAt: now - 1_000, accessToken: 'old', expiresAt: date(-1), refreshToken: 'refresh-a', refreshExpiresAt: date(300_000), profile };
const next = { accessToken: 'next', expiresAt: date(120_000), refreshToken: 'refresh-b', refreshExpiresAt: date(300_000), profile };
function deferred() {
  let resolve, reject;
  const promise = new Promise((yes, no) => { resolve = yes; reject = no; });
  return { promise, resolve, reject };
}
const response = (status) => ({ status });
const signal = () => new AbortController().signal;

function setup(refresh, options = {}) {
  const events = [];
  const renewal = new SessionRenewal({
    refresh: (token) => { events.push(['refresh', token]); return refresh(token); },
    save: options.save ?? (async (session) => { events.push(['save', session.refreshToken]); }),
    onExpired: () => { events.push(['expired']); },
    now: () => now,
  });
  renewal.setInactivityTimeout(options.timeout ?? 300);
  renewal.replace(options.stored ?? stored);
  return { renewal, events, resolve: (origin, rejected) => renewal.access(origin, rejected) };
}

test('expired access is renewed before any request, shared across independent callers and persisted', async () => {
  const server = deferred();
  const { renewal, events, resolve } = setup(() => server.promise);
  const actuallySent = [];
  const send = async (token) => { actuallySent.push(token); return response(200); };
  const first = withAuthenticatedRequest('old', signal(), true, send, undefined, resolve);
  const second = withAuthenticatedRequest('old', signal(), false, send, undefined, resolve);
  assert.deepEqual(events, [['refresh', 'refresh-a']]);
  assert.deepEqual(actuallySent, []);
  server.resolve(next);
  assert.deepEqual(await Promise.all([first, second]), [response(200), response(200)]);
  assert.equal(renewal.current().refreshToken, 'refresh-b');
  assert.deepEqual(actuallySent, ['next', 'next']);
  assert.deepEqual(events, [['refresh', 'refresh-a'], ['save', 'refresh-b']]);
});

test('401 on two GET requests uses one rotation and at most one replay per request', async () => {
  const { resolve, events } = setup(async () => next, { stored: { ...stored, expiresAt: date(120_000) } });
  const sent = [];
  const send = async (token) => { sent.push(token); return response(401); };
  await Promise.all([
    assert.rejects(withAuthenticatedRequest('old', signal(), true, send, undefined, resolve), { kind: 'unexpected', status: 401 }),
    assert.rejects(withAuthenticatedRequest('old', signal(), true, send, undefined, resolve), { kind: 'unexpected', status: 401 }),
  ]);
  assert.deepEqual(sent, ['old', 'old', 'next', 'next']);
  assert.deepEqual(events, [['refresh', 'refresh-a'], ['save', 'refresh-b']]);
});

test('a rejected write, upload or stream repairs credentials but does not replay the operation', async () => {
  for (const useCase of ['mutation', 'multipart', 'chat', 'transcription']) {
    const { events, resolve } = setup(async () => next, { stored: { ...stored, expiresAt: date(120_000) } });
    const sent = [];
    let discarded = false;
    await assert.rejects(withAuthenticatedRequest('old', signal(), false,
      async (token) => { sent.push(token); return response(401); },
      () => { discarded = true; }, resolve), { kind: 'sessionRecoveredRetry' });
    assert.deepEqual(sent, ['old'], useCase);
    assert.equal(discarded, true);
    assert.deepEqual(events, [['refresh', 'refresh-a'], ['save', 'refresh-b']]);
  }
});

test('concurrent renewal survives an abort and never sends the cancelled request', async () => {
  const server = deferred();
  const { resolve, events } = setup(() => server.promise);
  const abort = new AbortController();
  const cancelled = withAuthenticatedRequest('old', abort.signal, true, () => assert.fail('cancelled request was sent'), undefined, resolve);
  const live = withAuthenticatedRequest('old', signal(), true, async (token) => response(token === 'next' ? 200 : 500), undefined, resolve);
  abort.abort();
  await assert.rejects(cancelled, { name: 'AbortError' });
  server.resolve(next);
  assert.deepEqual(await live, response(200));
  assert.equal(events.filter(([event]) => event === 'refresh').length, 1);
});

test('an aborted or signed-out generation cannot activate a late rotation or access a different account', async () => {
  const server = deferred();
  const { renewal, resolve, events } = setup(() => server.promise);
  const stale = resolve('old');
  renewal.replace(null);
  renewal.replace({ ...next, accessToken: 'different-user', profile: { ...profile, id: 'b' } });
  server.resolve(next);
  await assert.rejects(stale, { kind: 'cancelled' });
  await assert.rejects(resolve('old'), { kind: 'cancelled' });
  assert.equal(renewal.current().profile.id, 'b');
  assert.deepEqual(events, [['refresh', 'refresh-a']]);
});

test('offline or server failures preserve an expired-access session for retry; definite refresh rejection clears it', async () => {
  for (const kind of ['offline', 'network', 'timeout', 'server']) {
    const { renewal, resolve, events } = setup(async () => { throw new AppError(kind); });
    await assert.rejects(resolve('old'), { kind });
    assert.equal(renewal.current().refreshToken, 'refresh-a');
    assert.equal(events.some(([event]) => event === 'expired'), false);
  }

  const { renewal, resolve, events } = setup(async () => { throw Object.assign(new Error('rejected'), { statusCode: 401 }); });
  await assert.rejects(resolve('old'), { kind: 'sessionExpired' });
  assert.equal(renewal.current(), null);
  assert.deepEqual(events, [['refresh', 'refresh-a'], ['expired']]);
});

test('a proactive refresh may use a still-valid bearer on a temporary failure, but a rejected bearer cannot be used again', async () => {
  const { resolve } = setup(async () => { throw new AppError('offline'); }, { stored: { ...stored, expiresAt: date(10_000) } });
  assert.equal(await resolve('old'), 'old');
  await assert.rejects(resolve('old', 'old'), { kind: 'offline' });
});

test('legacy sessions can keep using valid access, never exchange expired or missing credentials', async () => {
  const legacy = { lastInteractionAt: now - 1_000, accessToken: 'old', expiresAt: date(30_000), profile };
  const valid = setup(async () => assert.fail('Legacy access token must never be sent to refresh'), { stored: legacy });
  assert.equal(await valid.resolve('old'), 'old');
  await assert.rejects(valid.resolve('old', 'old'), { kind: 'sessionExpired' });

  const elapsed = setup(async () => assert.fail(), { stored: { ...legacy, expiresAt: date(-1) } });
  await assert.rejects(elapsed.resolve('old'), { kind: 'sessionExpired' });
  assert.deepEqual(elapsed.events, [['expired']]);
});

test('expired independent refresh credentials are not sent to the server', async () => {
  const { resolve, events } = setup(async () => assert.fail(), { stored: { ...stored, refreshExpiresAt: date(-1) } });
  await assert.rejects(resolve('old'), { kind: 'sessionExpired' });
  assert.deepEqual(events, [['expired']]);
});

test('a returned credential for a different account is never saved or adopted', async () => {
  const { resolve, renewal, events } = setup(async () => ({ ...next, profile: { ...profile, id: 'b' } }));
  await assert.rejects(resolve('old'), { kind: 'server' });
  assert.equal(renewal.current().profile.id, 'a');
  assert.deepEqual(events, [['refresh', 'refresh-a']]);
});

test('a temporary secure-store failure retains the rotated credentials and retries persistence, not rotation', async () => {
  const persisted = [];
  const { resolve, renewal, events } = setup(async () => next, {
    save: async (session) => { persisted.push(session.refreshToken); if (persisted.length === 1) throw new Error('Unavailable'); },
  });
  assert.equal(await resolve('old'), 'next');
  assert.equal(renewal.current().refreshToken, 'refresh-b');
  await renewal.retryPersistence();
  assert.deepEqual(events, [['refresh', 'refresh-a']]);
  assert.deepEqual(persisted, ['refresh-b', 'refresh-b']);
});

test('public requests pass through normally, including a public 401', async () => {
  const send = async (token) => { assert.equal(token, undefined); return response(401); };
  assert.deepEqual(await withAuthenticatedRequest(undefined, signal(), true, send, undefined, () => assert.fail()), response(401));
});

test('biometrics gates session recovery before falling back to a fresh sign-in', async () => {
  const calls = [];
  const deps = {
    readCredential: async () => { calls.push('unlock'); return { email: profile.email, password: 'fixture' }; },
    clearCredential: async () => assert.fail(), rememberAccount: async () => assert.fail(), setPendingCredential: () => assert.fail(),
    onAuthenticated: async () => assert.fail(), onVerificationRequired: () => assert.fail(), onCancelled: () => assert.fail(),
    login: async () => assert.fail('valid stored session must renew rather than requesting a new login'),
    restoreSession: async (email) => { assert.equal(email, profile.email); calls.push('restore'); return true; },
  };
  await completeBiometricSignIn(deps);
  assert.deepEqual(calls, ['unlock', 'restore']);
  await completeBiometricSignIn({
    ...deps,
    restoreSession: async () => { throw new AppError('offline'); },
    onFailure: error => calls.push(error.kind),
  });
  assert.deepEqual(calls, ['unlock', 'restore', 'unlock', 'offline']);
});

test('every HTTP transport uses the same token-provider lifecycle and only safe reads opt into replay', async () => {
  const source = await readFile(new URL('../src/shared/http/ApiHttpClient.ts', import.meta.url), 'utf8');
  const methods = [
    ['request', /signal, method === 'GET'/], ['requestJsonLines', /signal, false/],
    ['requestAudio', /signal, false/], ['requestBytes', /signal, true/], ['requestMultipart', /signal, false/],
  ];
  for (const [method, replay] of methods) {
    const block = source.split('public ' + method + '(')[1]?.split(/\n  (?:public|private) /)[0];
    assert.ok(block, method);
    assert.match(block, /withAuthenticatedRequest\(this.accessToken/);
    assert.match(block, replay);
    if (method === 'requestMultipart') {
      assert.match(block, /xhr\.ontimeout.*AppError\('timeout'\)/);
      assert.match(block, /xhr\.onerror.*TypeError\('Network request failed\.'\)/);
    }
  }
});

test('all credential-producing mobile auth flows use the native endpoints and refresh/logout stay public', async () => {
  const source = await readFile(new URL('../src/features/auth/services/AuthApiClient.ts', import.meta.url), 'utf8');
  for (const path of ['login', 'verify-email', 'google', 'google/register', 'verify-sign-in-otp', 'refresh', 'logout']) {
    assert.ok(source.includes("'/api/auth/mobile/" + path + "'"), path);
  }
  assert.match(source, /new AuthApiClient\(createPublicApiHttpClient\(\)\)/);
});

test('a delayed 401 uses an already rotated short-lived bearer without another rotation', async () => {
  const { resolve, events } = setup(async () => ({ ...next, expiresAt: date(20_000) }));
  assert.equal(await resolve('old'), 'next');
  assert.equal(await resolve('old', 'old'), 'next');
  assert.deepEqual(events, [['refresh', 'refresh-a'], ['save', 'refresh-b']]);
});
