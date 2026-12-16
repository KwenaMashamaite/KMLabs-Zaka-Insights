export const inactivityTimeoutOptions = [
  { seconds: 30, label: '30 seconds' },
  { seconds: 60, label: '1 minute' },
  { seconds: 120, label: '2 minutes' },
  { seconds: 300, label: '5 minutes' },
  { seconds: 420, label: '7 minutes' },
  { seconds: 600, label: '10 minutes' },
] as const;

export type InactivityTimeoutSeconds = typeof inactivityTimeoutOptions[number]['seconds'];
export const defaultInactivityTimeout: InactivityTimeoutSeconds = 120;

export function parseInactivityTimeout(value: string | null): InactivityTimeoutSeconds {
  return inactivityTimeoutOptions.find(({ seconds }) => String(seconds) === value)?.seconds ?? defaultInactivityTimeout;
}

export function inactivityTimeoutLabel(value: InactivityTimeoutSeconds): string {
  return inactivityTimeoutOptions.find(({ seconds }) => seconds === value)?.label ?? '2 minutes';
}
