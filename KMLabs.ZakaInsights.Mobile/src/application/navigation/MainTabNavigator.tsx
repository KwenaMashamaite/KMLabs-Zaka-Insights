import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { AuthSession } from '../../features/auth/models/AuthSession';
import { BudgetsView } from '../../features/budgets/presentation/BudgetsView';
import { HomeView, useHomeViewModel } from '../../features/home';
import { SavingsView } from '../../features/savings/presentation/SavingsView';
import { TransactionsNavigator } from '../../features/transactions/presentation/TransactionsNavigator';
import { UploadsView } from '../../features/uploads/presentation/UploadsView';
import { BottomTabIcon } from '../../shared/components/BottomTabIcon';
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
      <Tab.Screen name="Home" options={{ tabBarIcon: ({ color, size }) => <BottomTabIcon color={color} name="home" size={size} /> }}>
        {() => <HomeView viewModel={homeViewModel} />}
      </Tab.Screen>
      <Tab.Screen name="Transactions" options={{ tabBarIcon: ({ color, size }) => <BottomTabIcon color={color} name="transactions" size={size} /> }}>
        {() => <TransactionsNavigator session={session} />}
      </Tab.Screen>
      <Tab.Screen component={BudgetsView} name="Budgets" options={{ tabBarIcon: ({ color, size }) => <BottomTabIcon color={color} name="budgets" size={size} /> }} />
      <Tab.Screen component={SavingsView} name="Savings" options={{ tabBarIcon: ({ color, size }) => <BottomTabIcon color={color} name="savings" size={size} /> }} />
      <Tab.Screen name="More" options={{ tabBarIcon: ({ color, size }) => <BottomTabIcon color={color} name="more" size={size} /> }}>
        {() => <UploadsView session={session} />}
      </Tab.Screen>
    </Tab.Navigator>
  );
}
