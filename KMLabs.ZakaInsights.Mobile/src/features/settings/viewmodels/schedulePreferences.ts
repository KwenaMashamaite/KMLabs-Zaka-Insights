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
