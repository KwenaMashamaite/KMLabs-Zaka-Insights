import type { PreferenceValues } from '../models/SettingsEditorDefinition';

export function aiPreferenceRequest(values: PreferenceValues) {
  return {
    chatHistoryRetentionPeriod: values.chatHistoryRetentionPeriod,
    financialAdvisorEnabled: values.financialAdvisorEnabled,
    externalResearchEnabled: values.externalResearchEnabled,
  };
}
