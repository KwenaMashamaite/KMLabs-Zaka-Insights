import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useEffect, useMemo } from 'react';
import type { MainTabParamList } from '../../../application/navigation/navigationTypes';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import type { AuthSession } from '../../auth/models/AuthSession';
import { BudgetsApiClient } from '../../budgets/services/BudgetsApiClient';
import { getBudgetKey } from '../../budgets/viewmodels/useBudgetsOverviewViewModel';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import type { ChatStackParamList } from '../navigation/ChatNavigation';
import { FinancialChatClient } from '../services/FinancialChatClient';
import { disposeFinancialConversationSession } from '../viewmodels/financialConversationSession';
import { exactChatTransactions, referencedQueries } from '../viewmodels/structuredAnswer';
import { FinancialChatView } from './FinancialChatView';
import { ReferencedTransactionsView } from './ReferencedTransactionsView';

const Stack = createNativeStackNavigator<ChatStackParamList>();

export function ChatNavigator({ session }: { session: AuthSession }) {
  const reducedMotion = useReducedMotion();
  const { accountsClient, budgetClient, chatClient } = useMemo(() => {
    const http = createAuthenticatedApiHttpClient(session.accessToken);
    return {
      accountsClient: new TransactionsApiClient(http),
      budgetClient: new BudgetsApiClient(http),
      chatClient: new FinancialChatClient(http),
    };
  }, [session.accessToken, session.profile.id]);
  useEffect(() => () => disposeFinancialConversationSession(chatClient), [chatClient]);

  return (
    <Stack.Navigator initialRouteName="Workspace" screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen name="Workspace">{({ navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <FinancialChatView client={chatClient} onOpenRecord={async (record) => {
          if (!tabs) return false;
          if (record.kind === 4 || record.kind === 5) {
            tabs.navigate('More', { screen: 'Savings', initial: false, pop: true, params: {
              screen: 'GoalDetail', initial: false,
              params: { id: record.parentId ?? record.recordId, accountKey: null,
                linkedTargetId: record.kind === 5 ? record.recordId : undefined },
            } });
            return true;
          }
          if (!record.period) return false;
          const signal = new AbortController().signal;
          if (record.kind === 3 && record.provider) {
            const reference = { provider: record.provider, transactionId: record.recordId, date: record.period };
            const result = await accountsClient.queryTransactions(referencedQueries([reference]), signal);
            const [exact] = exactChatTransactions([reference], result.transactions);
            if (!exact) return false;
            tabs.navigate('Transactions', { screen: 'Details', params: { transaction: exact, returnTab: 'Chat' }, initial: false });
            return true;
          }
          const periodId = record.parentId ?? record.recordId;
          const [budgets, items] = await Promise.all([budgetClient.getBudgets(signal),
            record.kind === 2 ? budgetClient.getBudgetItems(record.period, undefined, signal) : Promise.resolve([])]);
          const exact = budgets.find(item => item.id === periodId && item.month.slice(0, 10) === record.period);
          const budgetItem = items.find(item => item.id === record.recordId && item.budgetId === periodId &&
            item.budgetMonth?.slice(0, 10) === record.period);
          if (!exact || (record.kind === 2 && !budgetItem)) return false;
          if (budgetItem) tabs.navigate('Budgets', { screen: 'BudgetItemDetail', params: { budget: exact, budgetItem, returnTab: 'Chat' }, initial: false });
          else tabs.navigate('Budgets', { screen: 'Overview', params: { linkedBudgetKey: getBudgetKey(exact) }, initial: false });
          return true;
        }} onRelated={(destination) => {
          switch (destination.page) {
            case 'transactions': navigation.navigate('ChatTransactions', { references: destination.references }); break;
            case 'budgets': tabs?.navigate('Budgets'); break;
            case 'savings': tabs?.navigate('More', { screen: 'Savings', initial: false, pop: true }); break;
            case 'accounts': tabs?.navigate('More', { screen: 'Accounts', pop: true }); break;
            case 'loans': tabs?.navigate('More', { screen: 'Loans', pop: true }); break;
            case 'reports': tabs?.navigate('More', { screen: 'Reports', pop: true }); break;
          }
        }} />;
      }}</Stack.Screen>
      <Stack.Screen name="ChatTransactions">{({ route, navigation }) => {
        const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
        return <ReferencedTransactionsView client={accountsClient} references={route.params.references} onBack={navigation.goBack}
          onOpen={(transaction) => tabs?.navigate('Transactions', { screen: 'Details', params: { transaction, returnTab: 'Chat' }, initial: false })} />;
      }}</Stack.Screen>
    </Stack.Navigator>
  );
}
