import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator, type NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useMemo, useState } from 'react';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import type { AuthSession } from '../../auth/models/AuthSession';
import { SavingsApiClient } from '../services/SavingsApiClient';
import { useSavingsAccounts } from '../viewmodels/useSavingsAccounts';
import { savingsAccountKey } from '../viewmodels/savingsBalances';
import { SavingsBalanceBreakdownView } from './SavingsBalanceBreakdownView';
import type { SavingsStackParamList } from './SavingsNavigation';
import { SavingsGoalForm } from './SavingsGoalForm';
import { SavingsGoalDetailView, SavingsGoalsView } from './SavingsGoalsView';
import { SavingsContributionsView } from './SavingsContributionsView';
import { SavingsView } from './SavingsView';

const Stack = createNativeStackNavigator<SavingsStackParamList>();

const panels = [
  { value: 'overview', label: 'Overview' },
  { value: 'contributions', label: 'Contributions' },
  { value: 'goals', label: 'Savings goals' },
  { value: 'breakdown', label: 'Balance breakdown' },
] as const;
type SavingsPanel = typeof panels[number]['value'];

function SavingsWorkspace({ client, accounts, navigation, onBack, onOpenUploads }: {
  client: SavingsApiClient;
  accounts: ReturnType<typeof useSavingsAccounts>;
  navigation: NativeStackNavigationProp<SavingsStackParamList, 'Current'>;
  onBack: () => void;
  onOpenUploads: () => void;
}) {
  const [panel, setPanel] = useState<SavingsPanel>('overview');
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const scope = selectedKey !== null && accounts.data && !accounts.data.some((account) => savingsAccountKey(account) === selectedKey)
    ? null : selectedKey;
  useEffect(() => { if (scope !== selectedKey) setSelectedKey(scope); }, [scope, selectedKey]);
  const workspaceTabs = <PanelTabs label="Savings workspace" options={panels} value={panel} onChange={setPanel} />;

  switch (panel) {
    case 'contributions':
      return <SavingsContributionsView client={client} accountKey={scope} onAccountChange={setSelectedKey}
        workspaceTabs={workspaceTabs} onBack={onBack} />;
    case 'goals':
      return <SavingsGoalsView client={client} accountKey={scope} onAccountChange={setSelectedKey}
        onOpen={(id, accountKey) => navigation.navigate('GoalDetail', { id, accountKey })}
        onCreate={(accountKey) => navigation.navigate('GoalForm', { accountKey })} workspaceTabs={workspaceTabs} onBack={onBack} />;
    case 'breakdown':
      return <SavingsBalanceBreakdownView accounts={accounts} accountKey={scope} workspaceTabs={workspaceTabs}
        onChooseAccount={() => setPanel('overview')} onBack={onBack} onOpenUploads={onOpenUploads} />;
    default:
      return <SavingsView accounts={accounts} selectedKey={scope} onSelect={setSelectedKey}
        workspaceTabs={workspaceTabs} onBack={onBack} onOpenUploads={onOpenUploads} />;
  }
}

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
          <SavingsWorkspace client={client} accounts={accounts} navigation={navigation}
            onBack={onBack} onOpenUploads={onOpenUploads} />
        )}
      </Stack.Screen>
      <Stack.Screen name="GoalForm">
        {({ navigation, route }) => <SavingsGoalForm client={client} accountKey={route.params.accountKey} goal={route.params.goal}
          onBack={navigation.goBack} onSaved={(goal, key) => {
            if (route.params.goal) navigation.goBack();
            else navigation.replace('GoalDetail', { id: goal.id, accountKey: key });
          }} />}
      </Stack.Screen>
      <Stack.Screen name="GoalDetail">
        {({ navigation, route }) => <SavingsGoalDetailView client={client} id={route.params.id}
          accountKey={route.params.accountKey} linkedTargetId={route.params.linkedTargetId} onEdit={(goal) => navigation.navigate('GoalForm', { goal, accountKey: route.params.accountKey })}
          onBack={navigation.goBack} />}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
