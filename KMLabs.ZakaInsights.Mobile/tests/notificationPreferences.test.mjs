import assert from 'node:assert/strict';
import test from 'node:test';
import { settingsEditors } from '../src/features/settings/viewmodels/settingsEditors.ts';

test('optional email settings map to the four server-controlled categories', () => {
  const { email } = settingsEditors;
  assert.equal(email.path, 'notifications');
  assert.match(email.notice, /essential/);
  assert.deepEqual(email.fields.map((field) => field.key), ['paySlipUploadRemindersEnabled',
    'budgetPeriodUpdatesEnabled', 'budgetFinalizationUpdatesEnabled', 'generatedReportEmailsEnabled']);
  assert.ok(email.fields.every((field) => field.kind === 'boolean'));
});
