import assert from 'node:assert/strict';
import test from 'node:test';
import { payslipScheduleRequest } from '../src/features/settings/viewmodels/schedulePreferences.ts';

test('the payslip request contains only expected fields and clears the override when disabled', () => {
  const values = { enabled: true, dayOfMonth: '12', runAt: '09:15', frequencyDays: '2', maxTimes: 4, timeZoneId: 'UTC' };
  assert.deepEqual(payslipScheduleRequest(values), { enabled: true, dayOfMonth: 12, runAt: '09:15:00', frequencyDays: 2, maxTimes: 4 });
  assert.deepEqual(payslipScheduleRequest({ ...values, enabled: false }), { enabled: false, dayOfMonth: null, runAt: null, frequencyDays: null, maxTimes: null });
});
