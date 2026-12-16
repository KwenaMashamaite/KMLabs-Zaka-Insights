import { exactChatTransactions, referencedQueries } from '../../chat/viewmodels/structuredAnswer';
import { getBudgetKey } from '../../budgets/viewmodels/useBudgetsOverviewViewModel';
import { BudgetReportEmailClient } from '../../documents/services/BudgetReportEmailClient';
import { AccountStatementHistoryView } from '../../accounts/presentation/AccountStatementHistoryView';
import { AccountStatementPdfView } from '../../accounts/presentation/AccountStatementPdfView';
import { InsightsBreakdownView } from '../../insights/presentation/InsightsBreakdownView';
import { LibraryPdfView } from '../../documents/presentation/LibraryPdfView';
import { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import type { AccountIdentity } from '../../accounts/models/AccountIdentity';
import { ReferencedTransactionsView } from '../../chat/presentation/ReferencedTransactionsView';
import { DocumentSecurityView } from '../../settings/presentation/DocumentSecurityView';
import { FeatureGuideView, FeatureGuidesView } from '../../about/presentation/FeatureGuidesView';
import { LoansView } from '../../loans/presentation/LoansView';
import { LoansClient } from '../../loans/services/LoansClient';
import { reportSectionPreferences } from '../../settings/viewmodels/reportPreferences';
import { PersonalAccessTokensView } from '../../settings/presentation/PersonalAccessTokensView';
import { PersonalAccessTokenClient } from '../../settings/services/PersonalAccessTokenClient';
import { CombinedCreditView } from '../../accounts/presentation/CombinedCreditView';
import { AccountDetailView } from '../../accounts/presentation/AccountDetailView';
import { AccountDetailsClient } from '../../accounts/services/AccountDetailsClient';
import { useEffect, useMemo, useState } from 'react';
import { disposeFinancialConversationSession } from '../../chat/viewmodels/financialConversationSession';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { AboutView, HowItWorksView } from '../../about/presentation/AboutView';
import { FinancialChatView } from '../../chat/presentation/FinancialChatView';
import { FinancialChatClient } from '../../chat/services/FinancialChatClient';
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
import { BudgetReportHistoryView } from '../../reports/presentation/BudgetReportHistoryView';
import { BudgetReportSnapshotView } from '../../reports/presentation/BudgetReportSnapshotView';
import { BudgetReportsClient } from '../../reports/services/BudgetReportsClient';
import { BudgetsApiClient } from '../../budgets/services/BudgetsApiClient';
import { SettingsEditor } from '../../settings/presentation/SettingsEditor';
import { settingsEditors } from '../../settings/viewmodels/settingsEditors';
import { SettingsSection, SettingsWorkspace } from '../../settings/presentation/SettingsWorkspace';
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
  const [insightsScope, setInsightsScope] = useState<TransactionFilterState>();
  const { settingsClient, reportsClient, budgetClient, accountsClient, profileClient, passwordClient, chatClient, documentClient, documentPdfClient, budgetEmailClient, creditClient, accountDetailsClient, tokenClient, loansClient } = useMemo(() => {
    const http = createAuthenticatedApiHttpClient(session.accessToken);
    return { loansClient: new LoansClient(http), settingsClient: new SettingsReadClient(http), reportsClient: new BudgetReportsClient(http), budgetClient: new BudgetsApiClient(http), accountsClient: new TransactionsApiClient(http), profileClient: new ProfileApiClient(http, session.profile.id), passwordClient: new UploadsApiClient(http), chatClient: new FinancialChatClient(http), documentClient: new DocumentLibraryClient(http), documentPdfClient: new DocumentPdfClient(http), budgetEmailClient: new BudgetReportEmailClient(http), tokenClient: new PersonalAccessTokenClient(http), accountDetailsClient: new AccountDetailsClient(http), creditClient: new CreditUtilizationClient(http) };
  }, [session.accessToken, session.profile.id]);
  useEffect(() => () => disposeFinancialConversationSession(chatClient), [chatClient]);
  const reducedMotion = useReducedMotion();
  return (
    <Stack.Navigator initialRouteName="Uploads" screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen name="Uploads">
        {() => <UploadsView session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Salary">
        {() => <SalaryNavigator session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Profile">{({ navigation }) => <ProfileView client={profileClient} onBack={navigation.goBack} onProfileSaved={onProfileSaved} onAccountDeleted={onAccountDeleted} />}</Stack.Screen>
      <Stack.Screen name="About">{({ navigation }) => <AboutView onBack={navigation.goBack}
        onHowItWorks={() => navigation.navigate('HowItWorks')} onFeatureGuides={() => navigation.navigate('FeatureGuides')} />}</Stack.Screen>
      <Stack.Screen name="FeatureGuides">{({ navigation }) => <FeatureGuidesView onBack={navigation.goBack}
        onOpenGuide={(id) => navigation.navigate('FeatureGuide', { id })} />}</Stack.Screen>
      <Stack.Screen name="FeatureGuide">{({ navigation, route }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        const id = route.params.id;
        return <FeatureGuideView id={id} onBack={navigation.goBack} onOpen={() => {
          switch (id) {
            case 'transactions': tabs?.navigate('Transactions', { screen: 'Ledger' }); break;
            case 'budgets': tabs?.navigate('Budgets'); break;
            case 'savings': tabs?.navigate('Savings'); break;
            case 'chat': navigation.navigate('Chat'); break;
            case 'insights': navigation.navigate('Insights'); break;
            case 'salary': navigation.navigate('Salary'); break;
            case 'reports': navigation.navigate('Reports'); break;
            case 'accounts': navigation.navigate('Accounts'); break;
            case 'documents': navigation.navigate('Documents'); break;
            case 'uploads': navigation.navigate('Uploads'); break;
            case 'settings': navigation.navigate('Settings'); break;
            case 'loans': navigation.navigate('Loans'); break;
          }
        }} />;
      }}</Stack.Screen>
      <Stack.Screen name="HowItWorks">{({ navigation }) => <HowItWorksView onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="Chat">{({ navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <FinancialChatView client={chatClient} onBack={navigation.goBack} onOpenRecord={async (record) => {
          if (!tabs) return false;
          if (record.kind === 4 || record.kind === 5) {
            tabs.navigate('Savings', { screen: 'GoalDetail', params: { id: record.parentId ?? record.recordId,
              accountKey: null, linkedTargetId: record.kind === 5 ? record.recordId : undefined }, initial: false });
            return true;
          }
          if (!record.period) return false;
          const signal = new AbortController().signal;
          if (record.kind === 3 && record.provider) {
            const reference = { provider: record.provider, transactionId: record.recordId, date: record.period };
            const result = await accountsClient.queryTransactions(referencedQueries([reference]), signal);
            const [exact] = exactChatTransactions([reference], result.transactions);
            if (!exact) return false;
            tabs.navigate('Transactions', { screen: 'Details', params: { transaction: exact }, initial: false });
            return true;
          }
          const periodId = record.parentId ?? record.recordId;
          const [budgets, items] = await Promise.all([budgetClient.getBudgets(signal),
            record.kind === 2 ? budgetClient.getBudgetItems(record.period, undefined, signal) : Promise.resolve([])]);
          const exact = budgets.find(item => item.id === periodId && item.month.slice(0, 10) === record.period);
          const budgetItem = items.find(item => item.id === record.recordId && item.budgetId === periodId &&
            item.budgetMonth?.slice(0, 10) === record.period);
          if (!exact || (record.kind === 2 && !budgetItem)) return false;
          if (budgetItem) tabs.navigate('Budgets', { screen: 'BudgetItemDetail', params: { budget: exact, budgetItem }, initial: false });
          else tabs.navigate('Budgets', { screen: 'Overview', params: { linkedBudgetKey: getBudgetKey(exact) }, initial: false });
          return true;
        }} onRelated={(destination) => {
          switch (destination.page) {
            case 'transactions': navigation.navigate('ChatTransactions', { references: destination.references }); break;
            case 'budgets': tabs?.navigate('Budgets'); break;
            case 'savings': tabs?.navigate('Savings'); break;
            case 'accounts': navigation.navigate('Accounts'); break;
            case 'loans': navigation.navigate('Loans'); break;
            case 'reports': navigation.navigate('Reports'); break;
          }
        }} />;
      }}</Stack.Screen>
      <Stack.Screen name="ChatTransactions">{({ route, navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <ReferencedTransactionsView client={accountsClient} references={route.params.references} onBack={navigation.goBack}
          onOpen={(transaction) => tabs?.navigate('Transactions', { screen: 'Details', params: { transaction }, initial: false })} />;
      }}</Stack.Screen>
      <Stack.Screen name="Documents">{({ navigation }) => <DocumentLibraryView client={documentClient} emailClient={budgetEmailClient} passwordClient={passwordClient}
        onBack={navigation.goBack} onOpen={(document) => navigation.navigate('LibraryPdf', { document })} />}</Stack.Screen>
      <Stack.Screen name="LibraryPdf">{({ navigation, route }) => <LibraryPdfView client={documentClient} pdf={documentPdfClient} emailClient={budgetEmailClient}
        document={route.params.document} passwordClient={passwordClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="Loans">{({ navigation }) => <LoansView client={loansClient} onBack={navigation.goBack} onUploads={() => navigation.navigate('Uploads')} />}</Stack.Screen>
      <Stack.Screen name="Accounts">{({ navigation }) => <AccountsPortfolioView client={accountsClient} onBack={navigation.goBack} removedAccount={removedAccount} onDismissRemoval={() => setRemovedAccount(undefined)}
        onCredit={(account) => navigation.navigate('CreditUtilization', account)}
        onCombinedCredit={() => navigation.navigate('CombinedCredit')} onAccount={(account) => navigation.navigate('AccountDetail', account)} />}</Stack.Screen>
      <Stack.Screen name="CombinedCredit">{({ navigation }) => <CombinedCreditView accounts={accountsClient} client={creditClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="AccountDetail">{({ navigation, route }) => <AccountDetailView client={accountsClient} writer={accountDetailsClient} identity={route.params}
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
      <Stack.Screen name="BudgetReportHistory">{({ navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <BudgetReportHistoryView client={reportsClient} budgets={budgetClient} onBack={navigation.goBack}
          onOpen={(budget) => tabs?.navigate('Budgets', { screen: 'ManagedBudgetItems', params: { budget }, initial: false })} />;
      }}</Stack.Screen>
      <Stack.Screen name="Reports">{({ navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <BudgetReportSnapshotView client={reportsClient} budgets={budgetClient} onBack={navigation.goBack}
          onHistory={() => navigation.navigate('BudgetReportHistory')}
          onOpenBudget={(budget, item) => {
            if (item) tabs?.navigate('Budgets', { screen: 'BudgetItemDetail', params: { budget, budgetItem: item }, initial: false });
            else tabs?.navigate('Budgets', { screen: 'ManagedBudgetItems', params: { budget }, initial: false });
          }} />;
      }}</Stack.Screen>
      <Stack.Screen name="Settings">{({ navigation }) => <SettingsWorkspace client={settingsClient} onBack={navigation.goBack}
        onOpen={(id, featureNames) => navigation.navigate('SettingsSection', { id, featureNames })}
        onEditor={(id, featureNames) => navigation.navigate('SettingsEditor', { id, featureNames })}
        onTokenSearch={() => navigation.navigate('PersonalAccessTokens')} />}</Stack.Screen>
      <Stack.Screen name="SettingsSection">{({ navigation, route }) => route.params.id === 'security'
        ? <DocumentSecurityView client={passwordClient} onBack={navigation.goBack} /> : <SettingsSection client={settingsClient}
        id={route.params.id} featureNames={route.params.featureNames} onBack={navigation.goBack}
        onEdit={(id) => navigation.navigate('SettingsEditor', { id, featureNames: route.params.featureNames })} onTokenAccess={() => navigation.navigate('PersonalAccessTokens')} />}</Stack.Screen>
      <Stack.Screen name="PersonalAccessTokens">{({ navigation }) => <PersonalAccessTokensView client={tokenClient} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="SettingsEditor">{({ navigation, route }) => <SettingsEditor client={settingsClient}
        definition={route.params.id === 'reportSections' ? reportSectionPreferences(route.params.featureNames?.includes('AdvancedBudgetReports') === true) : settingsEditors[route.params.id]}
        onReportSections={route.params.id === 'reportGeneration' ? () => navigation.push('SettingsEditor', { id: 'reportSections', featureNames: route.params.featureNames }) : undefined} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="InsightsBreakdown">{({ navigation, route }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        const filter = route.params.category ? route.params.filter : insightsScope ?? route.params.filter;
        return <InsightsBreakdownView client={accountsClient} filter={filter} selected={route.params.category} onBack={navigation.goBack}
          onFilters={() => navigation.navigate('InsightsScope', { filter })}
          onCategory={(category) => navigation.push('InsightsBreakdown', { filter, category })}
          onSettings={() => tabs?.navigate('Transactions', { screen: 'TransactionCategories', params: { month: filter.month }, initial: false })}
          onRecord={(transaction) => tabs?.navigate('Transactions', { screen: 'Details', params: { transaction }, initial: false })} />;
      }}</Stack.Screen>
      <Stack.Screen name="InsightsScope">{({ navigation, route }) => (
        <TransactionScopeView client={accountsClient} filter={route.params.filter} title="Financial filters" eyebrow="Insights"
          onCancel={navigation.goBack} onApply={(filter) => { setInsightsScope(filter); navigation.goBack(); }} />
      )}</Stack.Screen>
      <Stack.Screen name="Insights">
        {({ navigation }) => {
          const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
          return <InsightsOverviewView session={session} scope={insightsScope} onBreakdown={(filter) => navigation.navigate('InsightsBreakdown', { filter })} onFilters={(filter) => navigation.navigate('InsightsScope', { filter })} onBack={navigation.goBack} onOpenUploads={() => navigation.navigate('Uploads')}
            onOpenBudgets={() => tabs?.navigate('Budgets')} onOpenSavings={() => tabs?.navigate('Savings')}
            onOpenTransactions={(filter) => tabs?.navigate('Transactions', { screen: 'Ledger', params: { filter } })} />;
        }}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
