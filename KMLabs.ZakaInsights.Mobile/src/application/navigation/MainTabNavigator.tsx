import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { useState } from 'react';
import { Alert } from 'react-native';
import { AuthSession } from '../../features/auth/models/AuthSession';
import { BudgetsView } from '../../features/budgets/presentation/BudgetsView';
import { HomeView, useHomeViewModel } from '../../features/home';
import { MoreNavigator } from '../../features/more/presentation/MoreNavigator';
import { SignOutConfirmationModal } from '../../features/more/presentation/components/SignOutConfirmationModal';
import { useMoreMenuViewModel } from '../../features/more/viewmodels/useMoreMenuViewModel';
import { SavingsView } from '../../features/savings/presentation/SavingsView';
import { TransactionsNavigator } from '../../features/transactions/presentation/TransactionsNavigator';
import { MainTabBar } from './MainTabBar';
import { MainTabParamList } from './navigationTypes';

const Tab = createBottomTabNavigator<MainTabParamList>();

interface MainTabNavigatorProps {
  onSignOut: () => Promise<void>;
  session: AuthSession;
}

export function MainTabNavigator({ onSignOut, session }: MainTabNavigatorProps) {
  const homeViewModel = useHomeViewModel(session);
  const moreMenuViewModel = useMoreMenuViewModel();
  const [isSignOutConfirmationVisible, setIsSignOutConfirmationVisible] = useState(false);

  const confirmSignOut = async () => {
    setIsSignOutConfirmationVisible(false);

    try {
      await onSignOut();
    } catch {
      Alert.alert('Could not sign out', 'Please try again.');
    }
  };

  return (
    <>
      <Tab.Navigator
        tabBar={(props) => (
          <MainTabBar
            {...props}
            isMoreMenuOpen={moreMenuViewModel.isOpen}
            onCloseMore={moreMenuViewModel.close}
            onMorePress={moreMenuViewModel.open}
            onSignOutPress={() => setIsSignOutConfirmationVisible(true)}
          />
        )}
        screenOptions={{ headerShown: false }}
      >
        <Tab.Screen name="Home">
          {() => <HomeView viewModel={homeViewModel} />}
        </Tab.Screen>
        <Tab.Screen name="Transactions">
          {() => <TransactionsNavigator session={session} />}
        </Tab.Screen>
        <Tab.Screen name="Budgets">
          {() => <BudgetsView session={session} />}
        </Tab.Screen>
        <Tab.Screen component={SavingsView} name="Savings" />
        <Tab.Screen name="More">
          {() => <MoreNavigator session={session} />}
        </Tab.Screen>
      </Tab.Navigator>
      <SignOutConfirmationModal
        onCancel={() => setIsSignOutConfirmationVisible(false)}
        onConfirm={() => { void confirmSignOut(); }}
        visible={isSignOutConfirmationVisible}
      />
    </>
  );
}
