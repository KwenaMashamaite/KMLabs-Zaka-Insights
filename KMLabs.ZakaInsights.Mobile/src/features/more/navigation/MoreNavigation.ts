import type { SettingsSectionId } from '../../settings/models/SettingsSectionId';

export type MoreStackParamList = {
  Uploads: undefined;
  Salary: undefined;
  Insights: undefined;
  Settings: undefined;
  Reports: undefined;
  Accounts: undefined;
  Documents: undefined;
  Profile: undefined;
  Chat: undefined;
  SettingsSection: { id: SettingsSectionId; featureNames: string[] };
};
