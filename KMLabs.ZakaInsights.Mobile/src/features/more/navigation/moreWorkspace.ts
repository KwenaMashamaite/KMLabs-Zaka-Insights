import { workspaceStack } from '../../../application/navigation/workspaceStack';
import type { MoreStackParamList } from './MoreNavigation';

const detailRoots: Partial<Record<keyof MoreStackParamList, keyof MoreStackParamList>> = {
  InsightsBreakdown: 'Insights',
  InsightsTransactions: 'Insights',
  InsightsScope: 'Insights',
  AccountDetail: 'Accounts',
  AccountStatementHistory: 'Accounts',
  AccountStatementPdf: 'Accounts',
  CreditUtilization: 'Accounts',
  CombinedCredit: 'Accounts',
  LibraryPdf: 'Documents',
  CarFinanceAgreement: 'Loans',
  CarFinanceHistory: 'Loans',
  CarFinanceStatement: 'Loans',
  CarFinancePdf: 'Loans',
  CarFinanceUpload: 'Loans',
};

export const moreWorkspaceStack = workspaceStack<MoreStackParamList>((name) => detailRoots[name] ?? name);
