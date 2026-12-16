import assert from 'node:assert/strict';
import test from 'node:test';
import { emailPreferences as email } from '../src/features/settings/viewmodels/emailPreferences.ts';

test('optional email settings map to the four server-controlled categories', () => {
  assert.equal(email.path, 'notifications');
  assert.match(email.notice, /essential/);
  assert.deepEqual(email.fields.map((field) => field.key), ['paySlipUploadRemindersEnabled',
    'budgetPeriodUpdatesEnabled', 'budgetFinalizationUpdatesEnabled', 'generatedReportEmailsEnabled']);
  assert.ok(email.fields.every((field) => field.kind === 'boolean'));
});
