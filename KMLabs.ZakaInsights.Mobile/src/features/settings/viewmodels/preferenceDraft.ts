import type { PreferenceField, PreferenceValues } from '../models/SettingsEditorDefinition';

export function preferenceValue(values: PreferenceValues, path: string): unknown {
  const [root, child] = path.split('.');
  const value = values[root];
  if (!child) return value;
  return value && typeof value === 'object' ? (value as PreferenceValues)[child] : undefined;
}

export function applyPreferenceDraft(current: PreferenceValues, draft: PreferenceValues): PreferenceValues {
  const merged = { ...current };
  for (const [path, change] of Object.entries(draft)) {
    const [root, child, extra] = path.split('.');
    if (extra || [root, child].some((key) => key === '__proto__' || key === 'constructor' || key === 'prototype')) continue;
    if (!Object.hasOwn(current, root)) continue;
    if (!child) { merged[root] = change; continue; }
    const nested = merged[root];
    if (nested && typeof nested === 'object' && Object.hasOwn(nested, child)) {
      merged[root] = { ...nested, [child]: change };
    }
  }
  return merged;
}

export function preferenceChoice(field: PreferenceField, value: unknown) {
  return field.choices?.find((option) => option.value === value || option.aliases?.some((alias) => alias.toLowerCase() === String(value).toLowerCase()));
}

export function preferenceValueError(field: PreferenceField, value: unknown): string | undefined {
  switch (field.kind) {
    case 'boolean': return typeof value === 'boolean' ? undefined : 'A saved value is unavailable.';
    case 'choice': return preferenceChoice(field, value) ? undefined : 'Choose a supported value.';
    case 'integer': {
      const text = String(value ?? '');
      const number = Number(text);
      return /^\d+$/.test(text) && Number.isSafeInteger(number) && number >= (field.min ?? 0) && number <= (field.max ?? Number.MAX_SAFE_INTEGER)
        ? undefined : field.max === undefined ? 'Enter a whole number of at least ' + (field.min ?? 0) + '.'
          : 'Enter a whole number between ' + (field.min ?? 0) + ' and ' + field.max + '.';
    }
    case 'time': return /^([01]\d|2[0-3]):[0-5]\d(?::[0-5]\d(?:\.\d{1,7})?)?$/.test(String(value ?? '')) ? undefined : 'Enter a valid time in HH:mm.';
  }
}
