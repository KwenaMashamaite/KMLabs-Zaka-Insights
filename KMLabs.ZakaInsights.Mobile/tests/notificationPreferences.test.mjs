import assert from 'node:assert/strict';
import test from 'node:test';
import { emailPreferences as email } from '../src/features/settings/viewmodels/emailPreferences.ts';

test('optional email settings map to the four server-controlled categories', () => {
  assert.equal(email.path, 'notifications');
  assert.deepEqual(email.notice, ['Account verification, sign-in and password reset emails are essential and are not affected by these preferences.']);
  assert.deepEqual(email.fields.map((field) => field.key), ['paySlipUploadRemindersEnabled',
    'budgetPeriodUpdatesEnabled', 'budgetFinalizationUpdatesEnabled', 'generatedReportEmailsEnabled']);
  assert.ok(email.fields.every((field) => field.kind === 'boolean'));
});
