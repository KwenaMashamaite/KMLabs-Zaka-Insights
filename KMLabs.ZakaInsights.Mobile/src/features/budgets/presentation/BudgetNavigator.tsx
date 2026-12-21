import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';
import { TransactionChangesProvider } from '../../transactions/presentation/TransactionChanges';
import { ChangeTransactionCategoryView } from '../../transactions/presentation/screens/ChangeTransactionCategoryView';
import { EditTransactionDescriptionView } from '../../transactions/presentation/screens/EditTransactionDescriptionView';
import { EditTransactionNameView } from '../../transactions/presentation/screens/EditTransactionNameView';
import { OverrideHistoryView } from '../../transactions/presentation/screens/OverrideHistoryView';
import { SplitTransactionView } from '../../transactions/presentation/screens/SplitTransactionView';
import { TransactionDetailsView } from '../../transactions/presentation/screens/TransactionDetailsView';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { BudgetsApiClient } from '../services/BudgetsApiClient';
import { BudgetCategorySetupView, BudgetReferenceView } from './BudgetItemSetupView';
import { BudgetItemDetailView } from './BudgetItemDetailView';
import { BudgetItemFormView } from './BudgetItemFormView';
import { BudgetPeriodFormView } from './BudgetPeriodFormView';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetsOverviewView } from './BudgetsOverviewView';

const Stack = createNativeStackNavigator<BudgetStackParamList>();

interface BudgetNavigatorProps {
  session: AuthSession;
}

export function BudgetNavigator({ session }: BudgetNavigatorProps) {
  const reducedMotion = useReducedMotion();
  const client = useMemo(() => new BudgetsApiClient(createAuthenticatedApiHttpClient(session.accessToken)), [session.accessToken]);

  const transactionClient = useMemo(
    () => new TransactionsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );

  return <TransactionChangesProvider><Stack.Navigator initialRouteName="Overview" screenOptions={pageTransitionOptions(reducedMotion)}>
    <Stack.Screen name="Overview">{({ navigation, route }) => <BudgetsOverviewView client={client} navigation={navigation} savedPeriod={route.params} />}</Stack.Screen>
    <Stack.Screen name="BudgetItemDetail">{({ navigation, route }) => <BudgetItemDetailView budget={route.params.budget} budgetItem={route.params.budgetItem} client={client} navigation={navigation}
      transactionClient={transactionClient} routeKey={route.key} returnTab={route.params.returnTab} />}</Stack.Screen>
    <Stack.Screen name="Details">{({ navigation, route }) => <TransactionDetailsView navigation={navigation} transaction={route.params.transaction} />}</Stack.Screen>
    <Stack.Screen name="OverrideHistory">{({ navigation, route }) => <OverrideHistoryView client={transactionClient} navigation={navigation} transaction={route.params.transaction} />}</Stack.Screen>
    <Stack.Screen name="EditName">{({ navigation, route }) => <EditTransactionNameView client={transactionClient} onBack={navigation.goBack}
      transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="EditDescription">{({ navigation, route }) => <EditTransactionDescriptionView client={transactionClient} navigation={navigation}
      transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="ChangeCategory">{({ navigation, route }) => <ChangeTransactionCategoryView client={transactionClient} navigation={navigation}
      transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="Split">{({ navigation, route }) => <SplitTransactionView client={transactionClient} navigation={navigation}
      transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} split={route.params.split} backActionLabel="Back to budget item" />}</Stack.Screen>
    <Stack.Screen name="BudgetReference" component={BudgetReferenceView} />
    <Stack.Screen name="BudgetCategorySetup">{(props) => <BudgetCategorySetupView {...props} client={transactionClient} />}</Stack.Screen>
    <Stack.Screen name="BudgetItemForm" options={{ presentation: 'transparentModal' }}>
      {({ navigation, route }) => <BudgetItemFormView budget={route.params.budget} budgetItem={route.params.budgetItem}
        client={client} items={route.params.items} navigation={navigation} />}
    </Stack.Screen>
    <Stack.Screen name="BudgetPeriodForm">{({ navigation, route }) => <BudgetPeriodFormView budget={route.params.budget} budgets={route.params.budgets} client={client} navigation={navigation} />}</Stack.Screen>
  </Stack.Navigator></TransactionChangesProvider>;
}
