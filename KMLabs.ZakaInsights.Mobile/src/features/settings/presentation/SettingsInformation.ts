import type { InformationDocument } from 'kmlabs.components.reactnative';
import type { PreferenceField } from '../models/SettingsEditorDefinition';

export function settingHelp(title: string, introduction: string, notes: readonly string[] = []): InformationDocument {
  return { title, introduction, blocks: notes.length ? [{ type: 'section', title: 'What to know', bullets: notes }] : undefined };
}

export function fieldHelp(field: PreferenceField): InformationDocument | undefined {
  if (!field.description && !field.choices?.length && field.min === undefined && field.max === undefined) return;
  return settingHelp(field.label, field.description ?? 'Choose or enter the value you want this setting to use.', [
    ...(field.choices?.map(({ label }) => label) ?? []),
    ...(field.min !== undefined ? ['Minimum: ' + field.min] : []),
    ...(field.max !== undefined ? ['Maximum: ' + field.max] : []),
    ...(field.readOnly ? ['This value is shown for reference and cannot be changed here.'] : []),
  ]);
}

export const settingsHelp = {
  appearance: settingHelp('Theme', 'Choose how ZakaInsights looks on this device.', ['System follows the device appearance.', 'Light and Dark keep the chosen theme when your device appearance changes.']),
  timeout: settingHelp('Inactivity timeout', 'Choose how long this phone can sit idle before you are signed out.', ['This applies only to this device.', 'Activity keeps your session open when it can be renewed.']),
  security: settingHelp('Document password', 'A separate password is used to access protected financial documents.', ['If you forget it, request a one-time code by email to reset it.']),
  access: settingHelp('Personal access tokens', 'Access tokens allow an integration to access the budgets you authorize.', ['Grant only the permissions the integration needs.', 'Copy a new secret when it appears.', 'You cannot view it again later.']),
  permissions: settingHelp('Chat tool permissions', 'Choose what Financial Chat can see and do in each area.', ['Turning Read or Write off disables the individual operations underneath it.']),
};
