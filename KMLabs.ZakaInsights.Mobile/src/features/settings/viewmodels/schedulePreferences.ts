import type { PreferenceValues } from '../models/SettingsEditorDefinition';

export function scheduleTime(value: unknown): string {
  const time = String(value);
  return time.length === 5 ? time + ':00' : time;
}

export function payslipScheduleRequest(values: PreferenceValues) {
  const enabled = values.enabled === true;
  return {
    enabled,
    dayOfMonth: enabled ? Number(values.dayOfMonth) : null,
    runAt: enabled ? scheduleTime(values.runAt) : null,
    frequencyDays: enabled ? Number(values.frequencyDays) : null,
    maxTimes: enabled ? Number(values.maxTimes) : null,
  };
}

export function budgetDeliveryRequest(values: PreferenceValues) {
  const usesDefaultSchedule = values.usesDefaultSchedule === true;
  return {
    usesDefaultSchedule,
    dayOfMonth: usesDefaultSchedule ? null : Number(values.dayOfMonth),
    runAt: usesDefaultSchedule ? null : scheduleTime(values.runAt),
  };
}

export function knownDeliveryValidation(message: unknown): string | undefined {
  if (message === 'Create the next budget period before setting a custom delivery schedule.') return message;
  if (typeof message === 'string' && /^Choose a date after \d{1,2} [\p{L}]+ and before \d{1,2} [\p{L}]+\.$/u.test(message)) return message;
}
