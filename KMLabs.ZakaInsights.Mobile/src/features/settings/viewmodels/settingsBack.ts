import type { SettingsSelection } from './settingsPanels';

export type SettingsReturnPoint = { selection: SettingsSelection; query: string };

export function settingsBackTarget(query: string, trail: readonly SettingsReturnPoint[]) {
  if (query.trim()) return { kind: 'clearSearch' } as const;
  const parent = trail[trail.length - 1];
  return parent ? { kind: 'restore', parent } as const : { kind: 'workspace' } as const;
}
