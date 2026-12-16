import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import type { AuthSession } from '../../auth/models/AuthSession';
import { SavingsApiClient } from '../services/SavingsApiClient';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { SavingsBalanceBreakdownView } from './SavingsBalanceBreakdownView';
import type { SavingsStackParamList } from './SavingsNavigation';
import { SavingsGoalForm } from './SavingsGoalForm';
import { SavingsGoalDetailView, SavingsGoalsView } from './SavingsGoalsView';
import { SavingsContributionsView } from './SavingsContributionsView';
import { SavingsView } from './SavingsView';

const Stack = createNativeStackNavigator<SavingsStackParamList>();

export function SavingsNavigator({ session, onBack, onOpenUploads }: { session: AuthSession; onBack: () => void; onOpenUploads: () => void }) {
  const reducedMotion = useReducedMotion();
  const client = useMemo(
    () => new SavingsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );

  const accounts = useSavingsAccounts(client);

  return (
    <Stack.Navigator initialRouteName="Current" screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen name="Current">
        {({ navigation }) => (
          <SavingsView
            accounts={accounts}
            onBack={onBack}
            onOpenUploads={onOpenUploads}
            onContributions={(accountKey) => navigation.navigate('Contributions', { accountKey })}
            onGoals={(accountKey) => navigation.navigate('Goals', { accountKey })}
            onBreakdown={(accountKey) => navigation.navigate('BalanceBreakdown', { accountKey })}
          />
        )}
      </Stack.Screen>
      <Stack.Screen name="Contributions">
        {({ navigation, route }) => <SavingsContributionsView client={client} accountKey={route.params.accountKey}
          onBack={navigation.goBack} />}
      </Stack.Screen>
      <Stack.Screen name="GoalForm">
        {({ navigation, route }) => <SavingsGoalForm client={client} accountKey={route.params.accountKey} goal={route.params.goal}
          onBack={navigation.goBack} onSaved={(goal, key) => {
            if (route.params.goal) navigation.goBack();
            else navigation.replace('GoalDetail', { id: goal.id, accountKey: key });
          }} />}
      </Stack.Screen>
      <Stack.Screen name="Goals">
        {({ navigation, route }) => <SavingsGoalsView client={client} initialAccountKey={route.params.accountKey}
          onOpen={(id, accountKey) => navigation.navigate('GoalDetail', { id, accountKey })}
          onCreate={(accountKey) => navigation.navigate('GoalForm', { accountKey })} onBack={navigation.goBack} />}
      </Stack.Screen>
      <Stack.Screen name="GoalDetail">
        {({ navigation, route }) => <SavingsGoalDetailView client={client} id={route.params.id}
          accountKey={route.params.accountKey} linkedTargetId={route.params.linkedTargetId} onEdit={(goal) => navigation.navigate('GoalForm', { goal, accountKey: route.params.accountKey })}
          onBack={navigation.goBack} />}
      </Stack.Screen>
      <Stack.Screen name="BalanceBreakdown">
        {({ navigation, route }) => (
          <SavingsBalanceBreakdownView
            accountKey={route.params.accountKey}
            accounts={accounts}
            onBack={() => navigation.goBack()}
            onOpenUploads={onOpenUploads}
          />
        )}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
