import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import type { MainTabParamList } from '../../../application/navigation/navigationTypes';

export type HomeQuickAction = 'import-statement' | 'view-budgets' | 'view-transactions' | 'view-savings' | 'view-accounts';

export const homeQuickActions: readonly { id: HomeQuickAction; label: string; icon: 'upload' | 'budgets' | 'receipt' | 'wallet' | 'bank' }[] = [
  { id: 'import-statement', label: 'Import statement', icon: 'upload' },
  { id: 'view-budgets', label: 'View budgets', icon: 'budgets' },
  { id: 'view-transactions', label: 'View transactions', icon: 'receipt' },
  { id: 'view-savings', label: 'View savings', icon: 'wallet' },
  { id: 'view-accounts', label: 'View accounts', icon: 'bank' },
];

/** Opens the existing destination for a Home shortcut. */
export function navigateToHomeQuickAction(
  action: HomeQuickAction,
  navigation: Pick<BottomTabNavigationProp<MainTabParamList, 'Home'>, 'navigate'>,
): void {
  if (action === 'import-statement') {
    navigation.navigate('More', { screen: 'Uploads', pop: true });
    return;
  }

  switch (action) {
    case 'view-budgets':
      navigation.navigate('Budgets');
      return;
    case 'view-transactions':
      navigation.navigate('Transactions', { screen: 'Ledger', pop: true });
      return;
    case 'view-savings':
      navigation.navigate('More', { screen: 'Savings', initial: false, pop: true });
      return;
    case 'view-accounts':
      navigation.navigate('More', { screen: 'Accounts', pop: true });
      return;
  }
}
