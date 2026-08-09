import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { Alert } from 'react-native';
import { AuthSession } from '../../features/auth/models/AuthSession';
import { BudgetsView } from '../../features/budgets/presentation/BudgetsView';
import { HomeView, useHomeViewModel } from '../../features/home';
import { MoreMenuOptionId } from '../../features/more/models/MoreMenuOption';
import { MoreNavigator } from '../../features/more/presentation/MoreNavigator';
import { useMoreMenuViewModel } from '../../features/more/viewmodels/useMoreMenuViewModel';
import { SavingsView } from '../../features/savings/presentation/SavingsView';
import { TransactionsNavigator } from '../../features/transactions/presentation/TransactionsNavigator';
import { MainTabBar } from './MainTabBar';
import { MainTabParamList } from './navigationTypes';

const Tab = createBottomTabNavigator<MainTabParamList>();

interface MainTabNavigatorProps {
  session: AuthSession;
}

export function MainTabNavigator({ session }: MainTabNavigatorProps) {
  const homeViewModel = useHomeViewModel(session);
  const moreMenuViewModel = useMoreMenuViewModel();

  const handleMoreOption = (option: MoreMenuOptionId) => {
    moreMenuViewModel.close();

    if (option !== 'uploads' && option !== 'salary') {
      const label = option[0].toUpperCase() + option.slice(1);
      Alert.alert(label, `${label} is not available in the mobile app yet.`);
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
            onSelectMoreOption={handleMoreOption}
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
    </>
  );
}
