import assert from 'node:assert/strict';
import test from 'node:test';
import {
  normalizePasswordResetCode, validatePasswordReset,
} from '../src/features/auth/viewmodels/authValidation.ts';
import {
  PasswordRecoveryRequestGate, passwordRecoveryFailure, requestPasswordResetCode, resetPasswordAccount,
} from '../src/features/auth/services/passwordRecovery.ts';

const reset = {
  email: 'alex@example.test',
  code: '274831',
  password: 'disposable123',
};

test('reset code entry accepts pasted digits and strips separators and excess characters', () => {
  assert.equal(normalizePasswordResetCode('27 48-31'), reset.code);
  assert.equal(normalizePasswordResetCode('a12b345678'), '123456');
  assert.equal(normalizePasswordResetCode(''), '');
});

test('reset validation requires a complete code and the existing password rules', () => {
  assert.deepEqual(validatePasswordReset(reset.code, reset.password, reset.password), {});
  assert.deepEqual(Object.keys(validatePasswordReset('123', 'short', '')), ['code', 'password', 'confirmPassword']);
  for (const password of ['12345678', 'abcdefgh', 'abc1234']) {
    assert.equal(validatePasswordReset(reset.code, password, password).password,
      'Use at least 8 characters with letters and numbers.');
  }
  assert.equal(validatePasswordReset(reset.code, reset.password, 'different123').confirmPassword,
    'Your passwords do not match.');
});

test('requesting a code forwards the email and signal before opening the sent screen', async () => {
  const signal = new AbortController().signal;
  const events = [];
  await requestPasswordResetCode(reset.email, signal, async (body, receivedSignal) => {
    assert.equal(receivedSignal, signal);
    events.push(['request', body]);
    return 'Requested';
  }, (params) => events.push(['sent', params]));
  assert.deepEqual(events, [
    ['request', { email: reset.email }], ['sent', { email: reset.email }],
  ]);
});

test('a failed code request never navigates and can be retried', async () => {
  const events = [];
  const signal = new AbortController().signal;
  await assert.rejects(requestPasswordResetCode(reset.email, signal, async () => {
    throw new Error('offline');
  }, (params) => events.push(params)), /offline/);
  assert.deepEqual(events, []);
  await requestPasswordResetCode(reset.email, signal, async () => 'Requested', (params) => events.push(params));
  assert.deepEqual(events, [{ email: reset.email }]);
});

test('successful reset forwards only the existing API fields and completes after confirmation', async () => {
  const signal = new AbortController().signal;
  const events = [];
  await resetPasswordAccount(reset, signal, async (body, receivedSignal) => {
    assert.equal(receivedSignal, signal);
    events.push(['reset', body]);
    return 'Updated';
  }, () => events.push(['success']));
  assert.deepEqual(events, [['reset', reset], ['success']]);
});

test('failed reset keeps entries and never shows success; retry can complete', async () => {
  const values = { ...reset };
  const signal = new AbortController().signal;
  const events = [];
  await assert.rejects(resetPasswordAccount(values, signal, async () => {
    throw new Error('invalid or expired');
  }, () => events.push('success')), /invalid or expired/);
  assert.deepEqual(values, reset);
  assert.deepEqual(events, []);
  await resetPasswordAccount(values, signal, async () => 'Updated', () => events.push('success'));
  assert.deepEqual(events, ['success']);
});

test('expired and invalid codes offer a new code without exposing server data', () => {
  const feedback = passwordRecoveryFailure('reset-password', 400);
  assert.equal(feedback.codeInvalid, true);
  assert.match(feedback.message, /request a new one/);
  for (const status of [0, 429, 500, undefined]) {
    const result = passwordRecoveryFailure('reset-password', status);
    assert.notEqual(result.codeInvalid, true);
    assert.doesNotMatch(JSON.stringify(result), /alex@example|disposable123|274831|exception|https?:/i);
  }
  assert.match(passwordRecoveryFailure('request-code', 400).message, /email address/);
  assert.match(passwordRecoveryFailure('open-email').message, /email app/);
});

test('reset and new-code requests cannot overlap, and failure releases the guard', async () => {
  const gate = new PasswordRecoveryRequestGate();
  const events = [];
  let reject;
  const pending = new Promise((resolve, rejectPromise) => { reject = rejectPromise; });
  const first = gate.run(async () => { events.push('reset'); await pending; });
  await gate.run(async () => { events.push('resend'); });
  reject(new Error('offline'));
  await assert.rejects(first, /offline/);
  await gate.run(async () => { events.push('retry'); });
  assert.deepEqual(events, ['reset', 'retry']);
});

test('cancellation does not complete a reset', async () => {
  const controller = new AbortController();
  controller.abort();
  let completed = false;
  await assert.rejects(resetPasswordAccount(reset, controller.signal, async (body, signal) => {
    signal.throwIfAborted();
    return 'Updated';
  }, () => { completed = true; }), { name: 'AbortError' });
  assert.equal(completed, false);
});
