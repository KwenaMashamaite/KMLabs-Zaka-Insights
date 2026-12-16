import type { MoreDestinationId } from '../models/MoreMenuOption';
import type { MoreStackParamList } from './MoreNavigation';

const destinationRoutes: Record<MoreDestinationId, Exclude<keyof MoreStackParamList, 'SettingsSection' | 'HowItWorks' | 'FeatureGuides' | 'FeatureGuide' | 'ChatTransactions' | 'LibraryPdf' | 'BudgetReportHistory' | 'InsightsScope' | 'InsightsBreakdown' | 'CreditUtilization' | 'SettingsEditor' | 'AccountDetail' | 'AccountStatementHistory' | 'AccountStatementPdf' | 'CombinedCredit' | 'PersonalAccessTokens'>> = {
  salary: 'Salary',
  uploads: 'Uploads',
  insights: 'Insights',
  reports: 'Reports',
  accounts: 'Accounts',
  loans: 'Loans',
  documents: 'Documents',
  profile: 'Profile',
  chat: 'Chat',
  about: 'About',
  settings: 'Settings',
};

interface TabRoute {
  name: string;
  params?: object;
  state?: { index?: number; routes: readonly { name: string }[] };
}

export function getActiveMoreDestination(state: { index: number; routes: readonly TabRoute[] }): MoreDestinationId | undefined {
  const tab = state.routes[state.index];
  if (tab?.name !== 'More') {
    return undefined;
  }

  const nested = tab.state?.routes[tab.state.index ?? 0]?.name;
  const requested = tab.params && 'screen' in tab.params ? tab.params.screen : undefined;
  const name = nested ?? requested ?? 'Uploads';

  if (name === 'Salary') {
    return 'salary';
  }

  if (name === 'Settings' || name === 'SettingsSection' || name === 'SettingsEditor' || name === 'PersonalAccessTokens') return 'settings';

  if (name === 'Insights' || name === 'InsightsScope' || name === 'InsightsBreakdown') return 'insights';
  if (name === 'Reports' || name === 'BudgetReportHistory') return 'reports';
  if (name === "Accounts" || name === "CreditUtilization" || name === "AccountDetail" || name === "AccountStatementHistory" || name === "AccountStatementPdf" || name === "CombinedCredit") return "accounts";
  if (name === 'Loans') return 'loans';
  if (name === 'Documents' || name === 'LibraryPdf') return 'documents';
  if (name === 'Profile') return 'profile';
  if (name === 'Chat' || name === 'ChatTransactions') return 'chat';
  if (name === 'About' || name === 'HowItWorks' || name === 'FeatureGuides' || name === 'FeatureGuide') return 'about';

  if (name === 'Uploads') {
    return 'uploads';
  }

  return undefined;
}

export function getMoreDestinationRoute(destination: MoreDestinationId): Exclude<keyof MoreStackParamList, 'SettingsSection' | 'HowItWorks' | 'FeatureGuides' | 'FeatureGuide' | 'ChatTransactions' | 'LibraryPdf' | 'BudgetReportHistory' | 'InsightsScope' | 'InsightsBreakdown' | 'CreditUtilization' | 'SettingsEditor' | 'AccountDetail' | 'AccountStatementHistory' | 'AccountStatementPdf' | 'CombinedCredit' | 'PersonalAccessTokens'> {
  return destinationRoutes[destination];
}
