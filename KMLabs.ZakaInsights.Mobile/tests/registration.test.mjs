import assert from 'node:assert/strict';
import test from 'node:test';
import { buildRegistrationRequest, validateRegistration } from '../src/features/auth/viewmodels/authValidation.ts';
import { nextRegistrationField, registerPasswordAccount, RegistrationSubmission, registrationErrorMessage } from '../src/features/auth/services/RegistrationSubmission.ts';

const valid = {
  name: '  Alex  ', surname: '  Morgan ', email: '  ALEX@EXAMPLE.TEST ',
  password: 'test1234', confirmPassword: 'test1234',
};

test('registration validates each required field in keyboard order', () => {
  const errors = validateRegistration({ name: ' ', surname: '', email: 'bad', password: 'abc', confirmPassword: '' });
  assert.deepEqual(Object.keys(errors), ['name', 'surname', 'email', 'password', 'confirmPassword']);
  assert.equal(errors.confirmPassword, 'Repeat your password.');
  assert.equal(errors.email, 'Enter a valid email address.');
});

test('password validation preserves the length, letter, number and confirmation rules', () => {
  for (const password of ['12345678', 'abcdefgh', 'abc1234']) {
    const errors = validateRegistration({ ...valid, password, confirmPassword: password });
    assert.deepEqual(Object.keys(errors), ['password']);
  }
  assert.deepEqual(validateRegistration({ ...valid, password: 'abc12345', confirmPassword: 'abc12345' }), {});
  assert.deepEqual(validateRegistration({ ...valid, confirmPassword: 'different' }), {
    confirmPassword: 'Your passwords do not match.',
  });
});

test('keyboard advances through every field and stops at confirmation', () => {
  const fields = ['name'];
  let field = 'name';
  while ((field = nextRegistrationField(field)) !== null) {
    fields.push(field);
  }
  assert.deepEqual(fields, ['name', 'surname', 'email', 'password', 'confirmPassword']);
});

test('registration sends normalized values and forwards the email to verification after success', async () => {
  assert.deepEqual(validateRegistration(valid), {});
  const request = buildRegistrationRequest(valid);
  const expected = { name: 'Alex', surname: 'Morgan', email: 'alex@example.test', password: 'test1234' };
  assert.deepEqual(request, expected);
  const signal = new AbortController().signal;
  const events = [];
  await registerPasswordAccount(request, signal, async (body, receivedSignal) => {
    assert.equal(receivedSignal, signal);
    events.push(['register', body]);
    return 'Created';
  }, (params) => events.push(['verify', params]));
  assert.deepEqual(events, [['register', expected], ['verify', { email: expected.email }]]);
  assert.equal(valid.email, '  ALEX@EXAMPLE.TEST ');
});

test('failed registration preserves input and never opens verification', async () => {
  const values = { ...valid };
  const events = [];
  await assert.rejects(registerPasswordAccount(buildRegistrationRequest(values), new AbortController().signal,
    async () => { throw new Error('conflict'); }, (params) => events.push(params)), /conflict/);
  assert.deepEqual(values, valid);
  assert.deepEqual(events, []);
});

test('overlapping submissions are ignored and a failed request releases the guard', async () => {
  const submission = new RegistrationSubmission();
  const events = [];
  let rejectRequest;
  const pending = new Promise((resolve, reject) => { rejectRequest = reject; });
  const first = submission.run(async () => { events.push('first'); await pending; });
  await submission.run(async () => { events.push('duplicate'); });
  rejectRequest(new Error('offline'));
  await assert.rejects(first, /offline/);
  await submission.run(async () => { events.push('retry'); });
  assert.deepEqual(events, ['first', 'retry']);
});

test('registration errors offer a useful next action without exposing server details', () => {
  assert.match(registrationErrorMessage(409), /Sign in or use another email/);
  assert.match(registrationErrorMessage(0), /connection/);
  assert.match(registrationErrorMessage(500), /try again/);
});
