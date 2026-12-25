import type { LibraryDocument } from '../../documents/models/LibraryDocument';
import type { NavigatorScreenParams } from '@react-navigation/native';
import type { SalaryStackParamList } from '../../salary/presentation/SalaryNavigation';
import type { SavingsStackParamList } from '../../savings/presentation/SavingsNavigation';
import type { FeatureGuideId } from '../../about/viewmodels/featureGuides';
import type { AccountIdentity } from '../../accounts/models/AccountIdentity';
import type { SettingsSectionId } from '../../settings/models/SettingsSectionId';

import type { InsightView, InsightFlow } from '../../insights/models/FinancialInsights';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';

import type { CreditAccountIdentity } from '../../accounts/viewmodels/creditUtilization';

import type { SettingsEditorId } from '../../settings/viewmodels/settingsEditors';

export type MoreStackParamList = {
  Uploads: undefined;
  Salary: NavigatorScreenParams<SalaryStackParamList> | undefined;
  Insights: undefined;
  InsightsBreakdown: { filter: TransactionFilterState; category?: string; view?: InsightView; flow?: InsightFlow };
  InsightsTransactions: { filter: TransactionFilterState; category?: string; flow?: InsightFlow; merchant?: string };
  InsightsScope: { filter: TransactionFilterState };
  Settings: undefined;
  PersonalAccessTokens: undefined;
  SettingsEditor: { id: SettingsEditorId; featureNames?: string[] };
  Reports: undefined;
  Accounts: undefined;
  Loans: undefined;
  CarFinanceAgreement: { accountId: number };
  CarFinanceHistory: { accountId: number };
  CarFinanceStatement: { accountId: number; statementId: number };
  CarFinancePdf: { documentId: number };
  CarFinanceUpload: undefined;
  CombinedCredit: undefined;
  AccountDetail: AccountIdentity;
  AccountStatementHistory: AccountIdentity;
  AccountStatementPdf: { identity: AccountIdentity; month: string; documentId: number };
  CreditUtilization: CreditAccountIdentity & { name?: string };
  Documents: undefined;
  LibraryPdf: { document: LibraryDocument };
  Profile: undefined;
  Savings: NavigatorScreenParams<SavingsStackParamList> | undefined;
  About: undefined;
  HowItWorks: undefined;
  FeatureGuides: undefined;
  FeatureGuide: { id: FeatureGuideId };
  SettingsSection: { id: SettingsSectionId; featureNames: string[] };
};
