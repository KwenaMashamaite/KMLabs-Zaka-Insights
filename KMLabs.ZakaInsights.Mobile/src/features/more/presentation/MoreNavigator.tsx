import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { moreWorkspaceStack } from '../navigation/moreWorkspace';
import { settingsPanelFor } from '../../settings/viewmodels/settingsPanels';
import { BudgetReportEmailClient } from '../../documents/services/BudgetReportEmailClient';
import { AccountStatementHistoryView } from '../../accounts/presentation/AccountStatementHistoryView';
import { AccountStatementPdfView } from '../../accounts/presentation/AccountStatementPdfView';
import { InsightsTransactionsView } from '../../insights/presentation/InsightsTransactionsView';
import { InsightsOverviewClient } from '../../insights/services/InsightsOverviewClient';
import type { InsightFinding, InsightPeriod } from '../../insights/models/FinancialInsights';
import { createTransactionFilter } from '../../transactions/viewmodels/transactionFormatting';
import type { InsightRoute, InsightTransactionRoute } from '../../insights/presentation/InsightsOverviewView';
import { LibraryPdfView } from '../../documents/presentation/LibraryPdfView';
import { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import type { AccountIdentity } from '../../accounts/models/AccountIdentity';
import { LoansView } from '../../loans/presentation/LoansView';
import { CarFinanceAgreementView, CarFinanceHistoryView, CarFinanceStatementView } from '../../loans/presentation/CarFinanceViews';
import { CarFinancePdfView } from '../../loans/presentation/CarFinancePdfView';
import { LoansClient } from '../../loans/services/LoansClient';
import { PersonalAccessTokenClient } from '../../settings/services/PersonalAccessTokenClient';
import { CombinedCreditView } from '../../accounts/presentation/CombinedCreditView';
import { AccountDetailView } from '../../accounts/presentation/AccountDetailView';
import { AccountDetailsClient } from '../../accounts/services/AccountDetailsClient';
import { useMemo, useRef, useState } from 'react';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { AboutView } from '../../about/presentation/AboutView';
import type { FeatureGuideId } from '../../about/viewmodels/featureGuides';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { DocumentLibraryView } from '../../documents/presentation/DocumentLibraryView';
import { DocumentLibraryClient } from '../../documents/services/DocumentLibraryClient';
import { UploadsApiClient } from '../../uploads/services/UploadsApiClient';
import type { AuthProfile } from '../../auth/models/AuthApiTypes';
import { ProfileView } from '../../auth/presentation/ProfileView';
import { ProfileApiClient } from '../../auth/services/ProfileApiClient';
import { CreditUtilizationView } from '../../accounts/presentation/CreditUtilizationView';
import { CreditUtilizationClient } from '../../accounts/services/CreditUtilizationClient';
import { AccountsPortfolioView } from '../../accounts/presentation/AccountsPortfolioView';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import { BudgetReportSnapshotView } from '../../reports/presentation/BudgetReportSnapshotView';
import { BudgetReportsClient } from '../../reports/services/BudgetReportsClient';
import { getBudgetKey } from '../../budgets/viewmodels/useBudgetsOverviewViewModel';
import { BudgetsApiClient } from '../../budgets/services/BudgetsApiClient';
import { FinancialChatClient } from '../../chat/services/FinancialChatClient';
import { SettingsWorkspace } from '../../settings/presentation/SettingsWorkspace';
import { SettingsReadClient } from '../../settings/services/SettingsReadClient';
import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import type { MainTabParamList } from '../../../application/navigation/navigationTypes';
import { InsightsOverviewView } from '../../insights/presentation/InsightsOverviewView';
import { TransactionScopeView } from '../../transactions/presentation/screens/TransactionFiltersView';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthSession } from '../../auth/models/AuthSession';
import { SavingsNavigator } from '../../savings/presentation/SavingsNavigator';
import { SalaryNavigator } from '../../salary/presentation/SalaryNavigator';
import { UploadsView } from '../../uploads/presentation/UploadsView';
import { MoreStackParamList } from '../navigation/MoreNavigation';

const Stack = createNativeStackNavigator<MoreStackParamList>();

interface MoreNavigatorProps {
  session: AuthSession;
  onAccountDeleted: () => Promise<void>;
  onProfileSaved: (profile: AuthProfile) => void;
}

export function MoreNavigator({ session, onProfileSaved, onAccountDeleted }: MoreNavigatorProps) {
  const [removedAccount, setRemovedAccount] = useState<AccountIdentity>();
  const [insightsScope, setInsightsScope] = useWorkspacePosition<TransactionFilterState>('insightsScope', () => createTransactionFilter());
  const budgetPeriodRequest = useRef(0);
  const { settingsClient, chatClient, reportsClient, budgetClient, accountsClient, profileClient, passwordClient, documentClient, documentPdfClient, budgetEmailClient, creditClient, accountDetailsClient, tokenClient, loansClient, insightsClient } = useMemo(() => {
    const http = createAuthenticatedApiHttpClient(session.accessToken);
    return { insightsClient: new InsightsOverviewClient(http), loansClient: new LoansClient(http), settingsClient: new SettingsReadClient(http), chatClient: new FinancialChatClient(http), reportsClient: new BudgetReportsClient(http), budgetClient: new BudgetsApiClient(http), accountsClient: new TransactionsApiClient(http), profileClient: new ProfileApiClient(http, session.profile.id), passwordClient: new UploadsApiClient(http), documentClient: new DocumentLibraryClient(http), documentPdfClient: new DocumentPdfClient(http), budgetEmailClient: new BudgetReportEmailClient(http), tokenClient: new PersonalAccessTokenClient(http), accountDetailsClient: new AccountDetailsClient(http), creditClient: new CreditUtilizationClient(http) };
  }, [session.accessToken, session.profile.id]);
  const reducedMotion = useReducedMotion();
  function renderInsights(navigation: NativeStackNavigationProp<MoreStackParamList>, view: NonNullable<InsightRoute['view']>,
    category?: string, flow?: InsightRoute['flow']) {
    const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
    const open = (target: InsightRoute) => navigation.push('InsightsBreakdown', { filter: insightsScope, ...target });
    const openTransactions = (target: InsightTransactionRoute, period: InsightPeriod) => navigation.push('InsightsTransactions', {
      filter: { ...insightsScope, fromDate: period.from.slice(0, 10), toDate: period.to.slice(0, 10) },
      category: target.category, flow: target.flow, merchant: target.merchant,
    });
    const finding = (item: InsightFinding) => {
      switch (item.destination) {
        case 'budget':
          if (item.budgetId != null && item.budgetMonth) {
            const budgetId = item.budgetId;
            const month = item.budgetMonth;
            const openPeriod = () => tabs?.navigate('Budgets', { screen: 'Overview', params: {
              linkedBudgetKey: budgetId + ':' + month.slice(0, 7), linkedBudgetRequestId: ++budgetPeriodRequest.current,
            }, initial: false, pop: true });
            if (item.itemId != null) {
              const signal = new AbortController().signal;
              const requestId = ++budgetPeriodRequest.current;
              void Promise.all([budgetClient.getBudgetPeriod(budgetId, month, signal),
                budgetClient.getBudgetItem(item.itemId, budgetId, month, signal)]).then(([budget, budgetItem]) => {
                if (!navigation.isFocused() || requestId !== budgetPeriodRequest.current) return;
                if (budget && budgetItem) tabs?.navigate('Budgets', { screen: 'BudgetItemDetail',
                  params: { budget, budgetItem, returnTab: 'More' }, initial: false });
                else openPeriod();
              }).catch(() => { if (navigation.isFocused() && requestId === budgetPeriodRequest.current) openPeriod(); });
            } else openPeriod();
          } else tabs?.navigate('Budgets');
          break;
        case 'savings':
          if (item.itemId != null) navigation.navigate('Savings', { screen: 'GoalDetail', params: { id: item.itemId, accountKey: null }, initial: false });
          else navigation.navigate('Savings');
          break;
        case 'loans': navigation.navigate('Loans'); break;
        case 'position': open({ view: 'position' }); break;
        case 'category': open({ view: 'category', category: item.categoryName ?? '', flow: 'moneyOut' }); break;
        case 'fees': open({ view: 'categories', flow: 'fees' }); break;
        case 'income': open({ view: 'income' }); break;
        default: open({ view: 'spending' }); break;
      }
    };
    return <InsightsOverviewView client={insightsClient} scope={insightsScope} route={{ view, category, flow }}
      onBack={view === 'overview' ? undefined : navigation.goBack} onPeriod={setInsightsScope}
      onFilters={(filter) => navigation.navigate('InsightsScope', { filter })} onOpen={open}
      onOpenTransactions={openTransactions} onFinding={finding} onOpenUploads={() => navigation.navigate('Uploads')}
      onOpenBudgets={() => tabs?.navigate('Budgets')}
      onOpenCategorySettings={() => tabs?.navigate('Transactions', { screen: 'TransactionCategories', params: { month: insightsScope.month }, initial: false })}
      onOpenAccounts={() => navigation.navigate('Accounts')} onOpenSavings={() => navigation.navigate('Savings')}
      onOpenLoans={() => navigation.navigate('Loans')} />;
  }
  return (
    <Stack.Navigator initialRouteName="Uploads" UNSTABLE_router={moreWorkspaceStack} screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen name="Uploads">
        {() => <UploadsView session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Savings">
        {({ navigation }) => <SavingsNavigator session={session}
          onOpenUploads={() => navigation.navigate('Uploads', undefined, { pop: true })} />}
      </Stack.Screen>
      <Stack.Screen name="Salary">
        {() => <SalaryNavigator session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Profile">{() => <ProfileView client={profileClient} onProfileSaved={onProfileSaved} onAccountDeleted={onAccountDeleted} />}</Stack.Screen>
      <Stack.Screen name="About">{({ navigation }) => renderAbout(navigation)}</Stack.Screen>
      {/* Older navigation targets open the same on-page guide; there is no separate help UI. */}
      <Stack.Screen name="FeatureGuides">{({ navigation }) => renderAbout(navigation)}</Stack.Screen>
      <Stack.Screen name="FeatureGuide">{({ navigation, route }) => renderAbout(navigation, route.params.id)}</Stack.Screen>
      <Stack.Screen name="HowItWorks">{({ navigation }) => renderAbout(navigation)}</Stack.Screen>
      <Stack.Screen name="Documents">{() => <DocumentLibraryView client={documentClient} pdf={documentPdfClient} emailClient={budgetEmailClient} passwordClient={passwordClient} />}</Stack.Screen>
      <Stack.Screen name="LibraryPdf">{({ navigation, route }) => <LibraryPdfView client={documentClient} pdf={documentPdfClient} emailClient={budgetEmailClient}
        document={route.params.document} passwordClient={passwordClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="Loans">{({ navigation }) => <LoansView client={loansClient} onUploads={() => navigation.navigate('Uploads')}
        onFinanceUpload={() => navigation.push('CarFinanceUpload')}
        onAgreement={(accountId) => navigation.push('CarFinanceAgreement', { accountId })}
        onHistory={(accountId) => navigation.push('CarFinanceHistory', { accountId })} />}</Stack.Screen>
      <Stack.Screen name="CarFinanceAgreement">{({ navigation, route }) => <CarFinanceAgreementView client={loansClient} accountId={route.params.accountId}
        onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="CarFinanceHistory">{({ navigation, route }) => <CarFinanceHistoryView client={loansClient} accountId={route.params.accountId}
        onBack={navigation.goBack} onUploads={() => navigation.push('CarFinanceUpload')}
        onStatement={(accountId, statementId) => navigation.push('CarFinanceStatement', { accountId, statementId })} />}</Stack.Screen>
      <Stack.Screen name="CarFinanceStatement">{({ navigation, route }) => <CarFinanceStatementView client={loansClient} {...route.params}
        onBack={navigation.goBack} onPdf={(documentId) => navigation.push('CarFinancePdf', { documentId })} />}</Stack.Screen>
      <Stack.Screen name="CarFinancePdf">{({ navigation, route }) => <CarFinancePdfView client={documentClient} pdf={documentPdfClient}
        documentId={route.params.documentId} passwordClient={passwordClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="CarFinanceUpload">{({ navigation }) => <UploadsView session={session} initialMode="carFinance" onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="Accounts">{({ navigation }) => <AccountsPortfolioView client={accountsClient} creditClient={creditClient} removedAccount={removedAccount} onDismissRemoval={() => setRemovedAccount(undefined)}
        onCombinedCredit={() => navigation.navigate('CombinedCredit')} onAccount={(account) => navigation.navigate('AccountDetail', account)} />}</Stack.Screen>
      <Stack.Screen name="CombinedCredit">{({ navigation }) => <CombinedCreditView accounts={accountsClient} client={creditClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="AccountDetail">{({ navigation, route }) => <AccountDetailView client={accountsClient} creditClient={creditClient} writer={accountDetailsClient} identity={route.params}
        onStatements={(identity) => navigation.navigate('AccountStatementHistory', identity)}
        onRemoved={(identity) => { setRemovedAccount(identity); navigation.goBack(); }} onBack={navigation.goBack} onCredit={(account) => navigation.navigate('CreditUtilization', account)} />}</Stack.Screen>
      <Stack.Screen name="AccountStatementHistory">{({ navigation, route }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <AccountStatementHistoryView identity={route.params} client={accountsClient} writer={accountDetailsClient} onBack={navigation.goBack}
          onPdf={(month, documentId) => navigation.navigate('AccountStatementPdf', { identity: route.params, month, documentId })}
          onLedger={(filter) => tabs?.navigate('Transactions', { screen: 'Ledger', params: { filter } })} />;
      }}</Stack.Screen>
      <Stack.Screen name="AccountStatementPdf">{({ navigation, route }) => <AccountStatementPdfView {...route.params}
        accounts={accountsClient} pdf={documentPdfClient} passwordClient={passwordClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="CreditUtilization">{({ navigation, route }) => <CreditUtilizationView client={creditClient}
        account={route.params} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="Reports">{({ navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <BudgetReportSnapshotView client={reportsClient} budgets={budgetClient}
          onOpenBudget={(budget, item) => {
            if (item) tabs?.navigate('Budgets', { screen: 'BudgetItemDetail', params: { budget, budgetItem: item, returnTab: 'More' }, initial: false });
            else tabs?.navigate('Budgets', { screen: 'Overview',
              params: { linkedBudgetKey: getBudgetKey(budget), linkedBudgetRequestId: ++budgetPeriodRequest.current }, initial: false, pop: true });
          }} />;
      }}</Stack.Screen>
      <Stack.Screen name="Settings">{() => <SettingsWorkspace client={settingsClient} chatClient={chatClient} passwordClient={passwordClient} tokenClient={tokenClient} />}</Stack.Screen>
      <Stack.Screen name="SettingsSection">{({ route }) => <SettingsWorkspace
        client={settingsClient} chatClient={chatClient} passwordClient={passwordClient} tokenClient={tokenClient}
        initialSelection={settingsPanelFor({ type: 'section', id: route.params.id })} />}</Stack.Screen>
      <Stack.Screen name="PersonalAccessTokens">{() => <SettingsWorkspace
        client={settingsClient} chatClient={chatClient} passwordClient={passwordClient} tokenClient={tokenClient}
        initialSelection={settingsPanelFor({ type: 'tokens' })} />}</Stack.Screen>
      <Stack.Screen name="SettingsEditor">{({ route }) => <SettingsWorkspace
        client={settingsClient} chatClient={chatClient} passwordClient={passwordClient} tokenClient={tokenClient}
        initialSelection={settingsPanelFor({ type: 'editor', id: route.params.id })} />}</Stack.Screen>
      <Stack.Screen name="InsightsBreakdown">{({ navigation, route }) => renderInsights(navigation,
        route.params.view ?? (route.params.category !== undefined ? 'category' : 'categories'), route.params.category, route.params.flow)}</Stack.Screen>
      <Stack.Screen name="InsightsTransactions">{({ navigation, route }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <InsightsTransactionsView client={insightsClient} {...route.params} onBack={navigation.goBack}
          onRecord={(transaction) => tabs?.navigate('Transactions', { screen: 'Details', params: { transaction, returnTab: 'More' }, initial: false })} />;
      }}</Stack.Screen>
      <Stack.Screen name="InsightsScope">{({ navigation, route }) => (
        <TransactionScopeView client={accountsClient} filter={route.params.filter} title="Financial filters" eyebrow="Insights"
          onCancel={navigation.goBack} onApply={(filter) => { setInsightsScope(filter); navigation.goBack(); }} />
      )}</Stack.Screen>
      <Stack.Screen name="Insights">{({ navigation }) => renderInsights(navigation, 'overview')}</Stack.Screen>
    </Stack.Navigator>
  );
}

function renderAbout(navigation: NativeStackNavigationProp<MoreStackParamList>, initialTopic?: FeatureGuideId) {
  const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
  const destinations: Record<FeatureGuideId, () => void> = {
    home: () => tabs?.navigate('Home'),
    chat: () => tabs?.navigate('Chat'),
    transactions: () => tabs?.navigate('Transactions', { screen: 'Ledger' }),
    budgets: () => tabs?.navigate('Budgets'),
    uploads: () => navigation.navigate('Uploads'),
    accounts: () => navigation.navigate('Accounts'),
    savings: () => navigation.navigate('Savings'),
    salary: () => navigation.navigate('Salary', { screen: 'Payslips' }),
    benefits: () => navigation.navigate('Salary', { screen: 'Benefits', initial: false }),
    insights: () => navigation.navigate('Insights'),
    reports: () => navigation.navigate('Reports'),
    documents: () => navigation.navigate('Documents'),
    loans: () => navigation.navigate('Loans'),
    settings: () => navigation.navigate('Settings'),
    profile: () => navigation.navigate('Profile'),
  };
  return <AboutView initialTopic={initialTopic} onOpenWorkspace={(id) => destinations[id]()} />;
}
