import assert from 'node:assert/strict';
import test from 'node:test';
import { payslipScheduleRequest } from '../src/features/settings/viewmodels/schedulePreferences.ts';

test('the payslip request contains only expected fields and clears the override when disabled', () => {
  const values = { enabled: true, dayOfMonth: '12', runAt: '09:15', frequencyDays: '2', maxTimes: 4, timeZoneId: 'UTC' };
  assert.deepEqual(payslipScheduleRequest(values), { enabled: true, dayOfMonth: 12, runAt: '09:15:00', frequencyDays: 2, maxTimes: 4 });
  assert.deepEqual(payslipScheduleRequest({ ...values, enabled: false }), { enabled: false, dayOfMonth: null, runAt: null, frequencyDays: null, maxTimes: null });
});

test('default delivery clears the custom schedule and custom delivery requires the selected local time', async () => {
  const { budgetDeliveryRequest, knownDeliveryValidation } = await import('../src/features/settings/viewmodels/schedulePreferences.ts');
  const values = { dayOfMonth: 16, runAt: '18:05', generatedReportEmailsEnabled: true };
  assert.deepEqual(budgetDeliveryRequest({ ...values, usesDefaultSchedule: false }), { usesDefaultSchedule: false, dayOfMonth: 16, runAt: '18:05:00' });
  assert.deepEqual(budgetDeliveryRequest({ ...values, usesDefaultSchedule: true }), { usesDefaultSchedule: true, dayOfMonth: null, runAt: null });
  assert.match(knownDeliveryValidation('Choose a date after 20 March and before 20 April.'), /20 March/);
  assert.equal(knownDeliveryValidation('Unexpected error details'), undefined);
});
