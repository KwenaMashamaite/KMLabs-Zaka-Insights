import type { SettingsSectionId } from '../../settings/models/SettingsSectionId';

export type MoreStackParamList = {
  Uploads: undefined;
  Salary: undefined;
  Insights: undefined;
  Settings: undefined;
  Reports: undefined;
  BudgetReportHistory: undefined;
  Accounts: undefined;
  Documents: undefined;
  Profile: undefined;
  Chat: undefined;
  About: undefined;
  HowItWorks: undefined;
  SettingsSection: { id: SettingsSectionId; featureNames: string[] };
};
