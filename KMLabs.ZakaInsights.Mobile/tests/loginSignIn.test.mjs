import assert from 'node:assert/strict';
import test from 'node:test';
import { resolveBiometricPreference, completeAuthenticatedSignIn } from '../src/features/auth/services/loginBiometricPreference.ts';
import { resolveLoginResult } from '../src/features/auth/services/resolveLoginResult.ts';
import { isValidEmail, normalizeEmail } from '../src/features/auth/viewmodels/authValidation.ts';

const credential = { email: 'alex@example.test', password: 'test-password' };
const token = {
  accessToken: 'test-token',
  expiresAt: '2030-01-02T00:00:00Z',
  profile: { id: 'user-1', name: 'Alex', surname: 'M', email: credential.email, emailVerified: true },
};

test('password opt-in stages the supplied credential and opt-out stages removal', () => {
  assert.deepEqual(resolveBiometricPreference(true, false, credential), { kind: 'enable', credential });
  assert.deepEqual(resolveBiometricPreference(true, true, credential), { kind: 'enable', credential });
  assert.deepEqual(resolveBiometricPreference(false, true, credential), { kind: 'disable' });
  assert.deepEqual(resolveBiometricPreference(false, false, credential), { kind: 'unchanged' });
});

test('Google never stores a password and removes any prior account credential after success', () => {
  assert.deepEqual(resolveBiometricPreference(true, false, null), { kind: 'unchanged' });
  assert.deepEqual(resolveBiometricPreference(false, false, null), { kind: 'unchanged' });
  assert.deepEqual(resolveBiometricPreference(true, true, null), { kind: 'disable' });
  assert.deepEqual(resolveBiometricPreference(false, true, null), { kind: 'disable' });
});

test('a verification challenge carries all route fields and never exposes a session', () => {
  const result = resolveLoginResult({
    requiresOtp: true, maskedEmail: 'a***@example.test', otpChallengeId: 'challenge-1',
    otpCodeLength: 8, otpExpiresAt: '2030-01-01T00:10:00Z', token,
  }, credential.email, 6);
  assert.deepEqual(result, {
    kind: 'verification',
    params: {
      email: credential.email, maskedEmail: 'a***@example.test', otpChallengeId: 'challenge-1',
      otpCodeLength: 8, otpExpiresAt: '2030-01-01T00:10:00Z',
    },
  });
});

test('verification uses safe defaults and rejects an incomplete challenge', () => {
  assert.deepEqual(resolveLoginResult({
    requiresOtp: true, maskedEmail: '', otpChallengeId: 'challenge-2', otpCodeLength: 0,
  }, credential.email, 6), {
    kind: 'verification',
    params: { email: credential.email, maskedEmail: credential.email, otpChallengeId: 'challenge-2',
      otpCodeLength: 6, otpExpiresAt: null },
  });
  assert.deepEqual(resolveLoginResult({
    requiresOtp: true, maskedEmail: '', otpCodeLength: 6,
  }, credential.email, 6), { kind: 'invalid-challenge' });
});

test('only a valid session can complete sign-in', () => {
  assert.deepEqual(resolveLoginResult({
    requiresOtp: false, maskedEmail: '', otpCodeLength: 0, token,
  }, credential.email, 6), { kind: 'session', token });
  assert.deepEqual(resolveLoginResult({
    requiresOtp: false, maskedEmail: '', otpCodeLength: 0, token: null,
  }, credential.email, 6), { kind: 'invalid-session' });
});

test('session establishment precedes preference changes for password and verified sign-in', async () => {
  const events = [];
  let finishAuthentication;
  const authentication = new Promise((resolve) => { finishAuthentication = resolve; });
  const completion = completeAuthenticatedSignIn(token, {
    rememberAccount: async () => { events.push('remember'); },
    authenticate: async (value) => { events.push(['authenticate', value]); await authentication; },
    applyPreference: async () => { events.push(['save', credential]); },
    onPreferenceError: () => { events.push('warning'); },
  });

  await Promise.resolve();
  assert.deepEqual(events, ['remember', ['authenticate', token]]);
  finishAuthentication();
  await completion;
  assert.deepEqual(events, ['remember', ['authenticate', token], ['save', credential]]);
});

test('failed session establishment leaves the existing biometric preference untouched', async () => {
  const events = [];
  await assert.rejects(completeAuthenticatedSignIn(token, {
    rememberAccount: async () => { events.push('remember'); },
    authenticate: async () => { throw new Error('session storage unavailable'); },
    applyPreference: async () => { events.push('change'); },
    onPreferenceError: () => { events.push('warning'); },
  }), /session storage unavailable/);
  assert.deepEqual(events, ['remember']);
});

test('preference storage failure reports a warning after successful authentication', async () => {
  const events = [];
  await completeAuthenticatedSignIn(token, {
    rememberAccount: async () => { events.push('remember'); },
    authenticate: async (value) => { events.push(['authenticate', value]); },
    applyPreference: async () => { throw new Error('secure storage unavailable'); },
    onPreferenceError: () => { events.push('warning'); },
  });
  assert.deepEqual(events, ['remember', ['authenticate', token], 'warning']);
});

test('email normalization rejects malformed addresses before submission', () => {
  assert.equal(normalizeEmail('  ALEX@EXAMPLE.TEST  '), credential.email);
  assert.equal(isValidEmail(credential.email), true);
  for (const email of ['', 'alex', 'alex@', 'alex@example', 'a b@example.test']) {
    assert.equal(isValidEmail(email), false);
  }
});