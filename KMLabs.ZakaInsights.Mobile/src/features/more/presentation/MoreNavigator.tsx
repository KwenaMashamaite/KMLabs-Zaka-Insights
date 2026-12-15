import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import type { MainTabParamList } from '../../../application/navigation/navigationTypes';
import { InsightsOverviewView } from '../../insights/presentation/InsightsOverviewView';
import { createTransactionFilter } from '../../transactions/viewmodels/transactionFormatting';
import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthSession } from '../../auth/models/AuthSession';
import { SalaryNavigator } from '../../salary/presentation/SalaryNavigator';
import { UploadsView } from '../../uploads/presentation/UploadsView';
import { MoreStackParamList } from '../navigation/MoreNavigation';

const Stack = createNativeStackNavigator<MoreStackParamList>();

interface MoreNavigatorProps {
  session: AuthSession;
}

export function MoreNavigator({ session }: MoreNavigatorProps) {
  const reducedMotion = useReducedMotion();
  return (
    <Stack.Navigator initialRouteName="Uploads" screenOptions={{ animation: reducedMotion ? 'none' : 'slide_from_right', headerShown: false }}>
      <Stack.Screen name="Uploads">
        {() => <UploadsView session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Salary">
        {() => <SalaryNavigator session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Insights">
        {({ navigation }) => {
          const tabs = navigation.getParent() as BottomTabNavigationProp<MainTabParamList> | undefined;
          return <InsightsOverviewView session={session} onBack={navigation.goBack} onOpenUploads={() => navigation.navigate('Uploads')}
            onOpenBudgets={() => tabs?.navigate('Budgets')} onOpenSavings={() => tabs?.navigate('Savings')}
            onOpenTransactions={(month) => tabs?.navigate('Transactions', { screen: 'Ledger', params: { filter: createTransactionFilter(month) } })} />;
        }}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
