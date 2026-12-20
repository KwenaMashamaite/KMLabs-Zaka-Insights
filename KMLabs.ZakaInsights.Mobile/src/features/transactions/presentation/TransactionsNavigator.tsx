import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { AuthSession } from '../../auth/models/AuthSession';
import { TransactionStackParamList } from '../models/TransactionNavigation';
import { TransactionChangesProvider } from './TransactionChanges';
import { TransactionsApiClient } from '../services/TransactionsApiClient';
import { ChangeTransactionCategoryView } from './screens/ChangeTransactionCategoryView';
import { CategoryBreakdownView } from './screens/CategoryBreakdownView';
import { DerivedCategoriesView } from './screens/DerivedCategoriesView';
import { EditTransactionDescriptionView } from './screens/EditTransactionDescriptionView';
import { GroupingCategoryDetailView } from './screens/GroupingCategoryDetailView';
import { FutureOverrideDetailView } from './screens/FutureOverrideDetailView';
import { FutureOverridesView } from './screens/FutureOverridesView';
import { OverrideHistoryView } from './screens/OverrideHistoryView';
import { SplitTransactionView } from './screens/SplitTransactionView';
import { TransactionDetailsView } from './screens/TransactionDetailsView';
import { PersonalTransferForm } from './screens/PersonalTransferForm';
import { TransferRuleDetailView, TransferRulesView } from './screens/TransferRulesView';
import { TransactionLabelsView } from './screens/TransactionLabelsView';
import { TransactionCategoriesView } from './screens/TransactionCategoriesView';
import { TransactionFiltersView } from './screens/TransactionFiltersView';
import { TransactionsLedgerView } from './screens/TransactionsLedgerView';
import { TransactionLedgerSummaryView } from './screens/TransactionLedgerSummaryView';

import { EditTransactionNameView } from './screens/EditTransactionNameView';
import { TransactionNamesView } from './screens/TransactionNamesView';

const Stack = createNativeStackNavigator<TransactionStackParamList>();

interface TransactionsNavigatorProps {
  session: AuthSession;
}

export function TransactionsNavigator({ session }: TransactionsNavigatorProps) {
  const reducedMotion = useReducedMotion();
  const client = useMemo(
    () => new TransactionsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );

  return <TransactionChangesProvider><Stack.Navigator initialRouteName="Ledger" screenOptions={pageTransitionOptions(reducedMotion)}>
    <Stack.Screen name="Ledger">{({ navigation, route }) => <TransactionsLedgerView client={client} filter={route.params?.filter} navigation={navigation} routeKey={route.key} />}</Stack.Screen>
    <Stack.Screen name="Summary">{({ navigation, route }) => <TransactionLedgerSummaryView client={client} navigation={navigation} filter={route.params.filter} summaries={route.params.summaries} searchActive={route.params.searchActive} />}</Stack.Screen>
    <Stack.Screen name="Filters">{({ navigation, route }) => <TransactionFiltersView client={client} filter={route.params.filter} navigation={navigation} />}</Stack.Screen>
    <Stack.Screen name="Details">{({ navigation, route }) => <TransactionDetailsView navigation={navigation} transaction={route.params.transaction} returnTab={route.params.returnTab} />}</Stack.Screen>
    <Stack.Screen name="ChangeCategory">{({ navigation, route }) => <ChangeTransactionCategoryView client={client} navigation={navigation} transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="EditName">{({ navigation, route }) => <EditTransactionNameView client={client} onBack={navigation.goBack} transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="TransactionNames">{({ navigation, route }) => <TransactionNamesView client={client} onBack={navigation.goBack} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="EditDescription">{({ navigation, route }) => <EditTransactionDescriptionView client={client} navigation={navigation} transaction={route.params.transaction} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="Split">{({ navigation, route }) => <SplitTransactionView client={client} navigation={navigation} transaction={route.params.transaction} split={route.params.split} originRouteKey={route.params.originRouteKey} />}</Stack.Screen>
    <Stack.Screen name="OverrideHistory">{({ navigation, route }) => <OverrideHistoryView client={client} navigation={navigation} transaction={route.params.transaction} />}</Stack.Screen>
    <Stack.Screen name="DerivedCategories">{({ navigation, route }) => <DerivedCategoriesView client={client} navigation={navigation} initialMonth={route.params?.month} />}</Stack.Screen>
    <Stack.Screen name="CategoryBreakdown">{({ navigation, route }) => <CategoryBreakdownView category={route.params.category} client={client} month={route.params.month} navigation={navigation} routeKey={route.key} />}</Stack.Screen>
    <Stack.Screen name="TransferRules">{({ navigation, route }) => <TransferRulesView client={client} navigation={navigation}
      deletedRuleId={route.params?.deletedRuleId} deletedRuleName={route.params?.deletedRuleName} savedRule={route.params?.savedRule} />}</Stack.Screen>
    <Stack.Screen name="TransferRuleForm">{({ navigation, route }) => <PersonalTransferForm client={client} rule={route.params?.rule}
      onBack={navigation.goBack} onSaved={() => navigation.popTo('TransferRules', { savedRule: true })} />}</Stack.Screen>
    <Stack.Screen name="TransferRuleDetail">{(props) => <TransferRuleDetailView {...props} client={client} />}</Stack.Screen>
    <Stack.Screen name="TransactionLabels">{({ navigation }) => <TransactionLabelsView client={client} onBack={navigation.goBack} />}</Stack.Screen>
    <Stack.Screen name="TransactionCategories">{({ navigation, route }) => <TransactionCategoriesView client={client} navigation={navigation} initialMonth={route.params?.month} />}</Stack.Screen>
    <Stack.Screen name="GroupingCategory">{({ navigation, route }) => <GroupingCategoryDetailView client={client} navigation={navigation} categoryId={route.params.categoryId} month={route.params.month} routeKey={route.key} />}</Stack.Screen>
    <Stack.Screen name="FutureOverrides">{({ navigation, route }) => <FutureOverridesView client={client} navigation={navigation} cancelledRule={route.params?.cancelledRule} month={route.params?.month} />}</Stack.Screen>
    <Stack.Screen name="FutureOverrideDetail">{({ navigation, route }) => <FutureOverrideDetailView client={client} navigation={navigation} rule={route.params.rule} month={route.params.month} />}</Stack.Screen>
  </Stack.Navigator></TransactionChangesProvider>;
}
