import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { AuthSession } from '../../features/auth/models/AuthSession';
import { SignOutConfirmationProvider, useSignOutConfirmation } from '../../features/auth/presentation/SignOutConfirmationProvider';
import { BudgetsView } from '../../features/budgets/presentation/BudgetsView';
import { HomeView } from '../../features/home';
import { navigateToHomeQuickAction } from '../../features/home/navigation/homeQuickActions';
import { MoreNavigator } from '../../features/more/presentation/MoreNavigator';
import { useMoreMenuViewModel } from '../../features/more/viewmodels/useMoreMenuViewModel';
import { SavingsNavigator } from '../../features/savings/presentation/SavingsNavigator';
import { TransactionsNavigator } from '../../features/transactions/presentation/TransactionsNavigator';
import { MainTabBar } from './MainTabBar';
import { MainTabParamList } from './navigationTypes';

const Tab = createBottomTabNavigator<MainTabParamList>();

interface MainTabNavigatorProps {
  onAccountDeleted: () => Promise<void>;
  onSignOut: () => Promise<void>;
  onProfileSaved: (profile: AuthSession['profile']) => void;
  session: AuthSession;
}

export function MainTabNavigator({ onSignOut, session, onProfileSaved, onAccountDeleted }: MainTabNavigatorProps) {
  return (
    <SignOutConfirmationProvider onSignOut={onSignOut}>
      <MainTabs session={session} onProfileSaved={onProfileSaved} onAccountDeleted={onAccountDeleted} />
    </SignOutConfirmationProvider>
  );
}

function MainTabs({ session, onProfileSaved, onAccountDeleted }: Pick<MainTabNavigatorProps, 'session' | 'onProfileSaved' | 'onAccountDeleted'>) {
  const moreMenuViewModel = useMoreMenuViewModel();
  const requestSignOut = useSignOutConfirmation();

  return (
    <Tab.Navigator
      tabBar={(props) => (
        <MainTabBar
          {...props}
          isMoreMenuOpen={moreMenuViewModel.isOpen}
          onCloseMore={moreMenuViewModel.close}
          onMorePress={moreMenuViewModel.open}
          onSignOutPress={requestSignOut}
        />
      )}
      screenOptions={{ headerShown: false }}
    >
      <Tab.Screen name="Home">
        {({ navigation }) => (
          <HomeView session={session} onQuickAction={(action) => navigateToHomeQuickAction(action, navigation)}
            onProfile={() => navigation.navigate('More', { screen: 'Profile', pop: true })} />
        )}
      </Tab.Screen>
      <Tab.Screen name="Transactions">
        {() => <TransactionsNavigator session={session} />}
      </Tab.Screen>
      <Tab.Screen name="Budgets">
        {() => <BudgetsView session={session} />}
      </Tab.Screen>
      <Tab.Screen name="Savings">
        {({ navigation }) => <SavingsNavigator session={session} onOpenUploads={() => navigation.navigate('More', { screen: 'Uploads', pop: true })} />}
      </Tab.Screen>
      <Tab.Screen name="More">
        {() => <MoreNavigator session={session} onProfileSaved={onProfileSaved} onAccountDeleted={onAccountDeleted} />}
      </Tab.Screen>
    </Tab.Navigator>
  );
}
