import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { useRecordBack } from '../../../application/navigation/useRecordBack';
import { createNativeStackNavigator, type NativeStackScreenProps } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { BudgetsApiClient } from '../services/BudgetsApiClient';
import { BudgetReferenceView } from './BudgetItemRelationshipsView';
import { BudgetTransactionDetailView } from './BudgetTransactionDetailView';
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
    <Stack.Screen name="ManagedBudgetItems">{(props) => <ManagedBudgetItemsRoute {...props} client={client} />}</Stack.Screen>
    <Stack.Screen name="BudgetItemDetail">{({ navigation, route }) => <BudgetItemDetailView budget={route.params.budget} budgetItem={route.params.budgetItem} client={client} navigation={navigation} returnTab={route.params.returnTab} />}</Stack.Screen>
    <Stack.Screen name="BudgetReference" component={BudgetReferenceView} />
    <Stack.Screen name="BudgetTransactionDetail" component={BudgetTransactionDetailView} />
    <Stack.Screen name="BudgetItemForm">{({ navigation, route }) => <BudgetItemFormView budget={route.params.budget} budgetItem={route.params.budgetItem} client={client} items={route.params.items} navigation={navigation} />}</Stack.Screen>
    <Stack.Screen name="BudgetPeriodForm">{({ navigation, route }) => <BudgetPeriodFormView budget={route.params.budget} budgets={route.params.budgets} client={client} navigation={navigation} />}</Stack.Screen>
  </Stack.Navigator>;
}

function ManagedBudgetItemsRoute({ navigation, route, client }: NativeStackScreenProps<BudgetStackParamList, 'ManagedBudgetItems'> & { client: BudgetsApiClient }) {
  const onBack = useRecordBack(navigation, route.params.returnTab);
  return <ManagedBudgetItemsView budget={route.params.budget} client={client} onBack={onBack}
    onOpen={(budgetItem) => navigation.push('BudgetItemDetail', { budget: route.params.budget, budgetItem })} />;
}
