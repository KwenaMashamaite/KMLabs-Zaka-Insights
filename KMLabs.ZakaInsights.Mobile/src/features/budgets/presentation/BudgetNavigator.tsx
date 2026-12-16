import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { BudgetsApiClient } from '../services/BudgetsApiClient';
import { BudgetItemRelationshipsView, BudgetReferenceView } from './BudgetItemRelationshipsView';
import { BudgetTransactionDetailView } from './BudgetTransactionDetailView';
import { BudgetRecurringHistoryView } from './BudgetRecurringHistoryView';
import { BudgetItemDetailView } from './BudgetItemDetailView';
import { BudgetItemFormView } from './BudgetItemFormView';
import { BudgetPeriodFormView } from './BudgetPeriodFormView';
import { BudgetStackParamList } from './BudgetNavigation';
import { ManagedBudgetItemsView } from './ManagedBudgetItemsView';
import { BudgetsOverviewView } from './BudgetsOverviewView';

const Stack = createNativeStackNavigator<BudgetStackParamList>();

interface BudgetNavigatorProps {
  session: AuthSession;
}

export function BudgetNavigator({ session }: BudgetNavigatorProps) {
  const reducedMotion = useReducedMotion();
  const client = useMemo(() => new BudgetsApiClient(createAuthenticatedApiHttpClient(session.accessToken)), [session.accessToken]);

  return <Stack.Navigator initialRouteName="Overview" screenOptions={pageTransitionOptions(reducedMotion)}>
    <Stack.Screen name="Overview">{({ navigation, route }) => <BudgetsOverviewView client={client} navigation={navigation} savedPeriod={route.params} />}</Stack.Screen>
    <Stack.Screen name="ManagedBudgetItems">{({ navigation, route }) => <ManagedBudgetItemsView budget={route.params.budget} client={client} onBack={navigation.goBack} onOpen={(budgetItem) => navigation.push('BudgetItemDetail', { budget: route.params.budget, budgetItem })} />}</Stack.Screen>
    <Stack.Screen name="RecurringHistory">{({ navigation, route }) => <BudgetRecurringHistoryView client={client} navigation={navigation}
      budget={route.params.budget} item={route.params.item} />}</Stack.Screen>
    <Stack.Screen name="BudgetItemDetail">{({ navigation, route }) => <BudgetItemDetailView budget={route.params.budget} budgetItem={route.params.budgetItem} client={client} navigation={navigation} />}</Stack.Screen>
    <Stack.Screen name="BudgetItemRelationships" component={BudgetItemRelationshipsView} />
    <Stack.Screen name="BudgetReference" component={BudgetReferenceView} />
    <Stack.Screen name="BudgetTransactionDetail" component={BudgetTransactionDetailView} />
    <Stack.Screen name="BudgetItemForm">{({ navigation, route }) => <BudgetItemFormView budget={route.params.budget} budgetItem={route.params.budgetItem} client={client} items={route.params.items} navigation={navigation} />}</Stack.Screen>
    <Stack.Screen name="BudgetPeriodForm">{({ navigation, route }) => <BudgetPeriodFormView budget={route.params.budget} budgets={route.params.budgets} client={client} navigation={navigation} />}</Stack.Screen>
  </Stack.Navigator>;
}
