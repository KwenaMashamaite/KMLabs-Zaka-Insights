export type PreferencePath = 'financial' | 'notifications' | 'payslip-upload-reminders' | 'ai' | 'ai/context' | 'ai/dictation' | 'ai/opening' | 'ai/follow-up' | 'ai/write-approval' | 'ai/write-decisions' | 'ai/public-web-search' | 'budget-document-delivery';
export type PreferenceValues = Record<string, unknown>;

export interface PreferenceField {
  key: string;
  label: string;
  description?: string;
  readOnly?: boolean;
  kind: 'boolean' | 'integer' | 'time' | 'choice';
  choices?: { value: string | number; label: string; aliases?: string[] }[];
  visible?: (values: PreferenceValues) => boolean;
  min?: number;
  max?: number;
}

export interface SettingsEditorDefinition {
  title: string;
  description: string;
  /** Each item is a separate point in the information sheet. */
  notice?: readonly string[];
  showTimeZone?: boolean;
  path: PreferencePath;
  fields: PreferenceField[];
  resolveFields?: (values: PreferenceValues) => PreferenceField[];
  stateNotice?: (values: PreferenceValues) => string;
  locked?: (values: PreferenceValues) => string | undefined;
  toRequest?: (values: PreferenceValues) => unknown;
  savedMessage?: (values: PreferenceValues) => string;
}
