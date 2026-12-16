import assert from 'node:assert/strict';
import test from 'node:test';
import { restoreAuthSession } from '../src/features/auth/services/restoreAuthSession.ts';
import { resolveAuthStartup } from '../src/features/auth/services/resolveAuthStartup.ts';
import { completeBiometricSignIn } from '../src/features/auth/services/completeBiometricSignIn.ts';

const profile = { id: 'user-1', name: 'Alex', surname: 'M', email: 'alex@example.test', emailVerified: true };
const token = { accessToken: 'test-token', expiresAt: '2030-01-02T00:00:00Z', profile };
const credential = { email: profile.email, password: 'test-password' };
const now = Date.parse('2030-01-01T00:00:00Z');

function restoration(saved, verify = async () => profile) {
  const calls = [];
  return {
    calls,
    dependencies: {
      read: async () => saved,
      clear: async () => { calls.push('clear'); },
      verify: async (accessToken) => { calls.push(accessToken); return verify(accessToken); },
      now: () => now,
    },
  };
}

test('restoring a valid session verifies the token and uses the current profile', async () => {
  const updated = { ...profile, name: 'Avery' };
  const { calls, dependencies } = restoration(token, async () => updated);
  assert.deepEqual(await restoreAuthSession(dependencies), { ...token, profile: updated });
  assert.deepEqual(calls, ['test-token']);
});

test('no saved session does not contact the server or delete storage', async () => {
  const { calls, dependencies } = restoration(null);
  assert.equal(await restoreAuthSession(dependencies), null);
  assert.deepEqual(calls, []);
});

for (const [name, saved] of [
  ['expired at the boundary', { ...token, expiresAt: '2030-01-01T00:00:00Z' }],
  ['invalid expiry', { ...token, expiresAt: 'invalid' }],
  ['missing token', { ...token, accessToken: ' ' }],
  ['invalid profile', { ...token, profile: { id: 'user-1' } }],
  ['malformed data', 'invalid'],
]) {
  test('a session with ' + name + ' is cleared without verification', async () => {
    const { calls, dependencies } = restoration(saved);
    assert.equal(await restoreAuthSession(dependencies), null);
    assert.deepEqual(calls, ['clear']);
  });
}

test('a revoked session or mismatched account is cleared', async () => {
  for (const verified of [null, { ...profile, id: 'user-2' }]) {
    const { calls, dependencies } = restoration(token, async () => verified);
    assert.equal(await restoreAuthSession(dependencies), null);
    assert.deepEqual(calls, ['test-token', 'clear']);
  }
});

test('offline and invalid verification responses preserve the saved session for retry', async () => {
  for (const verify of [async () => { throw new Error('offline'); }, async () => ({ id: 'user-1' })]) {
    const { calls, dependencies } = restoration(token, verify);
    await assert.rejects(restoreAuthSession(dependencies));
    assert.deepEqual(calls, ['test-token']);
  }
});

test('storage failures propagate without starting verification', async () => {
  const { calls, dependencies } = restoration(token);
  dependencies.read = async () => { throw new Error('storage'); };
  await assert.rejects(restoreAuthSession(dependencies), /storage/);
  assert.deepEqual(calls, []);
});

function startup(restored, available, enabled, account) {
  const calls = [];
  return {
    calls,
    dependencies: {
      restoreSession: async () => { calls.push('restore'); return restored; },
      getAvailability: async () => { calls.push('availability'); return { isAvailable: available }; },
      isBiometricEnabled: async () => { calls.push('enabled'); return enabled; },
      hasAccountData: async () => { calls.push('account'); return account; },
    },
  };
}

test('opted-in launches require the native prompt even with a valid saved session', async () => {
  for (const savedSession of [true, false]) {
    const { calls, dependencies } = startup(savedSession, true, true, true);
    assert.equal(await resolveAuthStartup(dependencies), 'biometric');
    assert.deepEqual(calls, ['enabled', 'availability']);
  }
});

test('unavailable biometrics route to sign in without restoring a valid session', async () => {
  const { calls, dependencies } = startup(true, false, true, true);
  assert.equal(await resolveAuthStartup(dependencies), 'login');
  assert.deepEqual(calls, ['enabled', 'availability']);
});

test('a failed biometric preference read never restores a session', async () => {
  const { calls, dependencies } = startup(true, true, false, true);
  dependencies.isBiometricEnabled = async () => { calls.push('enabled'); throw new Error('storage'); };
  await assert.rejects(resolveAuthStartup(dependencies), /storage/);
  assert.deepEqual(calls, ['enabled']);
});

test('a valid session can be restored when biometrics are not enabled', async () => {
  const { calls, dependencies } = startup(true, true, false, true);
  assert.equal(await resolveAuthStartup(dependencies), 'restored');
  assert.deepEqual(calls, ['enabled', 'restore']);
});

for (const [account, expected] of [[true, 'login'], [false, 'welcome']]) {
  test('without a saved session or biometric opt-in, route to ' + expected, async () => {
    const { calls, dependencies } = startup(false, true, false, account);
    assert.equal(await resolveAuthStartup(dependencies), expected);
    assert.deepEqual(calls, ['enabled', 'restore', 'account']);
  });
}


test('successful native confirmation supplies account identity to recovery, not a password', async () => {
  const events = [];
  await completeBiometricSignIn({
    readEnrolledEmail: async () => { events.push('prompt'); return credential.email; },
    restoreSession: async (email) => { events.push(['restore', email]); return true; },
    onCancelled: () => assert.fail('unexpected cancellation'),
    onFailure: () => assert.fail('unexpected failure'),
  });
  assert.deepEqual(events, ['prompt', ['restore', credential.email]]);
});

test('cancellation leaves the user signed out without trying recovery', async () => {
  let cancelled = 0;
  await completeBiometricSignIn({
    readEnrolledEmail: async () => { throw Object.assign(new Error(), { name: 'BiometricAuthenticationCancelledError' }); },
    restoreSession: async () => assert.fail('cancelled user cannot recover'),
    onCancelled: () => { cancelled++; },
    onFailure: () => assert.fail('unexpected failure'),
  });
  assert.equal(cancelled, 1);
});

test('an invalidated native credential reaches terminal recovery cleanup', async () => {
  let cancelled = 0;
  await completeBiometricSignIn({
    readEnrolledEmail: async () => null,
    restoreSession: async (email) => { assert.equal(email, null); return false; },
    onCancelled: () => { cancelled++; },
    onFailure: () => assert.fail('unexpected failure'),
  });
  assert.equal(cancelled, 1);
});
