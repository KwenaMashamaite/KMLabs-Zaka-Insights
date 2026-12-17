import type { PreferenceValues, SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

function availableOptions(values: PreferenceValues): { value: string; label: string }[] {
  if (!Array.isArray(values.availableStrategies)) return [];
  return values.availableStrategies.flatMap((option: unknown) => {
    if (!option || typeof option !== 'object' || !('key' in option) || !('label' in option)
      || typeof option.key !== 'string' || typeof option.label !== 'string') return [];
    return [{ value: option.key, label: option.label }];
  });
}

export const chatContextPreferences: SettingsEditorDefinition = {
  title: 'Chat context',
  description: 'Choose how much history Financial Chat uses for new replies',
  notice: ['Changing this setting does not delete, shorten or rewrite saved conversations.'],
  path: 'ai/context',
  fields: [],
  resolveFields: (values) => [{
    key: 'selectedStrategyKey', label: 'Context strategy', kind: 'choice', choices: availableOptions(values),
  }],
  stateNotice: (values) => 'Effective strategy: ' +
    (availableOptions(values).find((option) => option.value === values.effectiveStrategyKey)?.label ?? 'Off'),
  locked: (values) => values.enabled !== true ? 'Context reduction is unavailable under the current app settings.' : undefined,
  toRequest: (values) => ({ strategyKey: values.selectedStrategyKey }),
};
