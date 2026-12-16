import { activateAuthenticatedSession } from '../src/features/auth/services/activateAuthenticatedSession.ts';
import { completeAuthenticatedSignIn } from '../src/features/auth/services/loginBiometricPreference.ts';
import assert from 'node:assert/strict';
import test from 'node:test';
import {
  normalizeVerificationCode, VerificationRequestGate, VerificationSession, VerificationSessionError,
  verificationExpiryTime, verificationFailure, verificationHasExpired, updateSignInVerificationChallenge,
} from '../src/features/auth/services/verificationCode.ts';

const token = {
  accessToken: 'test-token', expiresAt: '2030-01-02T00:00:00Z',
  profile: { id: 'user-1', name: 'Alex', surname: 'M', email: 'alex@example.test', emailVerified: true },
};

test('code entry accepts pasted digits and removes separators at the configured length', () => {
  assert.equal(normalizeVerificationCode('12 34-56', 6), '123456');
  assert.equal(normalizeVerificationCode('a12b3456789', 8), '12345678');
  assert.equal(normalizeVerificationCode('', 6), '');
});

test('expiry uses the supplied timestamp and ignores missing or invalid dates', () => {
  assert.equal(verificationExpiryTime('2030-01-01T00:00:00Z'), Date.parse('2030-01-01T00:00:00Z'));
  assert.equal(verificationExpiryTime(null), null);
  assert.equal(verificationExpiryTime('invalid'), null);
  const expiry = verificationExpiryTime('2030-01-01T00:00:00Z');
  assert.equal(verificationHasExpired(expiry, expiry - 1), false);
  assert.equal(verificationHasExpired(expiry, expiry), true);
  assert.equal(verificationHasExpired(null, expiry), false);
});

test('invalid email and sign-in codes share safe guidance with distinct recovery actions', () => {
  const email = verificationFailure('verify-email', 400);
  const signIn = verificationFailure('verify-sign-in', 400);
  assert.equal(email.codeInvalid, true);
  assert.match(email.message, /email address/);
  assert.equal(signIn.codeInvalid, true);
  assert.match(signIn.message, /request a new one/);
});

test('an unavailable resend challenge requires a new sign-in without disclosing account details', () => {
  const result = verificationFailure('resend-sign-in', 400);
  assert.equal(result.restartRequired, true);
  assert.match(result.message, /Sign in again/);
  for (const status of [0, 429, 500, undefined]) {
    const feedback = verificationFailure('verify-sign-in', status);
    assert.doesNotMatch(JSON.stringify(feedback), /https?:|exception|user-1|alex@example/i);
    assert.notEqual(feedback.codeInvalid, true);
  }
});

test('verify and resend cannot overlap, and the gate releases after failure', async () => {
  const gate = new VerificationRequestGate();
  const events = [];
  let reject;
  const pending = new Promise((resolve, rejectPromise) => { reject = rejectPromise; });
  const verify = gate.run(async () => { events.push('verify'); await pending; });
  await gate.run(async () => { events.push('resend'); });
  reject(new Error('offline'));
  await assert.rejects(verify, /offline/);
  await gate.run(async () => { events.push('resend'); });
  assert.deepEqual(events, ['verify', 'resend']);
});

test('an invalid code does not authenticate and can be retried', async () => {
  const session = new VerificationSession();
  const events = [];
  await assert.rejects(session.complete(async () => { throw new Error('invalid'); },
    () => events.push('verified'), async () => { events.push('authenticated'); }), /invalid/);
  await session.complete(async () => token, () => events.push('verified'),
    async (value) => { events.push(['authenticated', value]); });
  assert.deepEqual(events, ['verified', ['authenticated', token]]);
});

test('a local session failure retries without verifying a consumed code again', async () => {
  const session = new VerificationSession();
  const events = [];
  const verify = async () => { events.push('verify'); return token; };
  const verified = () => { events.push('verified'); };
  await assert.rejects(session.complete(verify, verified, async () => {
    throw new Error('storage failure');
  }), VerificationSessionError);
  assert.match(verificationFailure('verify-sign-in', undefined, true).message, /code was accepted/);
  await session.complete(verify, verified, async (value) => { events.push(['authenticated', value]); });
  assert.deepEqual(events, ['verify', 'verified', ['authenticated', token]]);
});

test('a successful resend replaces the challenge and retains omitted display details', () => {
  const current = {
    otpChallengeId: 'old-challenge', otpCodeLength: 6,
    otpExpiresAt: '2030-01-01T00:00:00Z', maskedEmail: 'a***@example.test',
  };
  const response = {
    requiresOtp: true, otpChallengeId: 'new-challenge', otpCodeLength: 8,
    otpExpiresAt: '2030-01-01T00:05:00Z', maskedEmail: 'b***@example.test',
  };
  assert.deepEqual(updateSignInVerificationChallenge(current, response), {
    otpChallengeId: 'new-challenge', otpCodeLength: 8,
    otpExpiresAt: '2030-01-01T00:05:00Z', maskedEmail: 'b***@example.test',
  });
  assert.deepEqual(updateSignInVerificationChallenge(current, {
    requiresOtp: true, otpChallengeId: null, otpCodeLength: 0, maskedEmail: '',
  }), { ...current, otpExpiresAt: null });
  assert.equal(current.otpChallengeId, 'old-challenge');
});

test('OTP is accepted before deferred biometric enrollment and Home waits for enrollment', async () => {
  const session = new VerificationSession();
  const events = [];
  let finishEnrollment, startedEnrollment;
  const started = new Promise(resolve => { startedEnrollment = resolve; });
  const complete = session.complete(
    async () => { events.push('verify OTP'); return token; },
    () => { events.push('verified'); },
    value => completeAuthenticatedSignIn(value, {
      rememberAccount: async () => { events.push('remember'); },
      authenticate: (verified, beforeActivation) => activateAuthenticatedSession(verified, {
        save: async () => { events.push('saved'); },
        activate: () => { events.push('Home'); },
      }, beforeActivation),
      applyPreference: async () => {
        events.push('enroll');
        await new Promise(resolve => { finishEnrollment = resolve; startedEnrollment(); });
      },
      onPreferenceError: () => { events.push('warning'); },
    }),
  );
  await started;
  assert.deepEqual(events, ['verify OTP', 'verified', 'remember', 'saved', 'enroll']);
  finishEnrollment();
  await complete;
  assert.equal(events.at(-1), 'Home');
});
