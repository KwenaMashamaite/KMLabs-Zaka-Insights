import { test } from 'node:test';
import assert from 'node:assert/strict';
import { AppError } from '../src/shared/errors/AppError.ts';
import { authRequestFailure, authRequestWasCancelled } from '../src/features/auth/services/authRequestFailure.ts';
import { requestPasswordResetCode, resetPasswordAccount } from '../src/features/auth/services/passwordRecovery.ts';
import { VerificationSession } from '../src/features/auth/services/verificationCode.ts';
import { registerPasswordAccount } from '../src/features/auth/services/RegistrationSubmission.ts';

const authError = (statusCode, message) => Object.assign(new Error(message), { name: 'AuthApiError', statusCode });

test('public auth rejections do not emit active-session expiry; useful validation survives', () => {
  assert.equal(authRequestFailure(authError(401, 'Invalid email or password.')).kind, 'validation');
  assert.equal(authRequestFailure(authError(400, 'Check the latest code.')).message, 'Check the latest code.');
  assert.equal(authRequestFailure(authError(429, 'internal')).kind, 'rateLimited');
  assert.equal(authRequestFailure(new AppError('sessionExpired', { status: 401 })).kind, 'validation');
});

test('offline, connection, timeout and backend failures stay distinct', () => {
  for (const kind of ['offline', 'network', 'timeout', 'server']) {
    const failure = new AppError(kind);
    assert.equal(authRequestFailure(failure), failure);
  }
  assert.equal(authRequestFailure(authError(500, 'Database backend failed')).kind, 'server');
  assert.equal(authRequestFailure(authError(0, 'Could not prepare the sign-in screen.')).kind, 'unexpected');
  assert.doesNotMatch(authRequestFailure(authError(403, 'System.NullReferenceException at https://localhost')).message, /localhost|Exception/);
});

test('a cancelled or superseded form does not surface errors or continue to the next screen', async () => {
  const controller = new AbortController();
  const abortingResponse = async () => { controller.abort(); return 'complete'; };
  assert.equal(authRequestWasCancelled(new AppError('cancelled'), controller.signal), true);
  let entered = false;
  const continueFlow = () => { entered = true; };
  await requestPasswordResetCode('tester@example.test', controller.signal, abortingResponse, continueFlow);
  await resetPasswordAccount({ email: 'tester@example.test', code: '000000', password: 'test-not-used' }, controller.signal, abortingResponse, continueFlow);
  await registerPasswordAccount({}, controller.signal, abortingResponse, continueFlow);
  assert.equal(entered, false);
});

test('a late OTP response never installs a session on a dismissed request', async () => {
  const controller = new AbortController();
  const session = new VerificationSession();
  let installed = false;
  await session.complete(async () => {
    controller.abort();
    return {};
  }, () => { throw new Error('OTP completion ran after cancellation'); }, async () => { installed = true; }, controller.signal);
  assert.equal(installed, false);
});
