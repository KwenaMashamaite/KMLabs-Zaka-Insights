import type { SettingsSectionId } from '../../settings/models/SettingsSectionId';

import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';

export type MoreStackParamList = {
  Uploads: undefined;
  Salary: undefined;
  Insights: undefined;
  InsightsScope: { filter: TransactionFilterState };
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
