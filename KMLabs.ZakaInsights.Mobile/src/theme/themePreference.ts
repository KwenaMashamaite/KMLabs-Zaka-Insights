import type { ThemeMode } from './ThemeMode';

export type ThemePreference = ThemeMode | 'system';

export function readThemePreference(value: unknown): ThemePreference {
  return value === 'light' || value === 'dark' ? value : 'system';
}

export function resolveThemePreference(preference: ThemePreference, device: unknown): ThemeMode {
  return preference === 'system' ? device === 'light' ? 'light' : 'dark' : preference;
}
