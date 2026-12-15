import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo } from 'react';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import type { AuthSession } from '../../auth/models/AuthSession';
import { SavingsApiClient } from '../services/SavingsApiClient';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { SavingsBalanceBreakdownView } from './SavingsBalanceBreakdownView';
import type { SavingsStackParamList } from './SavingsNavigation';
import { SavingsGoalDetailView, SavingsGoalsView } from './SavingsGoalsView';
import { SavingsContributionsView } from './SavingsContributionsView';
import { SavingsView } from './SavingsView';

const Stack = createNativeStackNavigator<SavingsStackParamList>();

export function SavingsNavigator({ session, onOpenUploads }: { session: AuthSession; onOpenUploads: () => void }) {
  const reducedMotion = useReducedMotion();
  const client = useMemo(
    () => new SavingsApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );

  const accounts = useSavingsAccounts(client);

  return (
    <Stack.Navigator initialRouteName="Current" screenOptions={{ headerShown: false, animation: reducedMotion ? 'none' : 'slide_from_right' }}>
      <Stack.Screen name="Current">
        {({ navigation }) => (
          <SavingsView
            accounts={accounts}
            onOpenUploads={onOpenUploads}
            onContributions={(accountKey) => navigation.navigate('Contributions', { accountKey })}
            onGoals={(accountKey) => navigation.navigate('Goals', { accountKey })}
            onBreakdown={(accountKey) => navigation.navigate('BalanceBreakdown', { accountKey })}
          />
        )}
      </Stack.Screen>
      <Stack.Screen name="Contributions">
        {({ navigation, route }) => <SavingsContributionsView client={client} accountKey={route.params.accountKey} onBack={navigation.goBack} />}
      </Stack.Screen>
      <Stack.Screen name="Goals">
        {({ navigation, route }) => <SavingsGoalsView client={client} initialAccountKey={route.params.accountKey}
          onOpen={(id, accountKey) => navigation.navigate('GoalDetail', { id, accountKey })} onBack={navigation.goBack} />}
      </Stack.Screen>
      <Stack.Screen name="GoalDetail">
        {({ navigation, route }) => <SavingsGoalDetailView client={client} id={route.params.id}
          accountKey={route.params.accountKey} onBack={navigation.goBack} />}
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
