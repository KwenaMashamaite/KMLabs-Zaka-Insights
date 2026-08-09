import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { AuthSession } from '../../features/auth/models/AuthSession';
import { BudgetsView } from '../../features/budgets/presentation/BudgetsView';
import { HomeView, useHomeViewModel } from '../../features/home';
import { MoreView } from '../../features/more/presentation/MoreView';
import { SavingsView } from '../../features/savings/presentation/SavingsView';
import { TransactionsNavigator } from '../../features/transactions/presentation/TransactionsNavigator';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { MainTabParamList } from './navigationTypes';

const Tab = createBottomTabNavigator<MainTabParamList>();

interface MainTabNavigatorProps {
  session: AuthSession;
}

export function MainTabNavigator({ session }: MainTabNavigatorProps) {
  const { colors } = useAppTheme();
  const homeViewModel = useHomeViewModel(session);

  return (
    <Tab.Navigator
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: colors.text,
        tabBarInactiveTintColor: colors.quiet,
        tabBarStyle: { backgroundColor: colors.surface, borderTopColor: colors.softBorder },
        tabBarLabelStyle: { fontSize: 11, fontWeight: '700' },
      }}
    >
      <Tab.Screen name="Home">
        {() => <HomeView viewModel={homeViewModel} />}
      </Tab.Screen>
      <Tab.Screen name="Transactions">
        {() => <TransactionsNavigator session={session} />}
      </Tab.Screen>
      <Tab.Screen component={BudgetsView} name="Budgets" />
      <Tab.Screen component={SavingsView} name="Savings" />
      <Tab.Screen component={MoreView} name="More" />
    </Tab.Navigator>
  );
}
