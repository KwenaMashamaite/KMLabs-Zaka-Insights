import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import type { MainTabParamList } from '../../../application/navigation/navigationTypes';

export type HomeQuickAction = 'import-statement' | 'view-budgets';

export const homeQuickActions: readonly { id: HomeQuickAction; label: string; icon: 'upload' | 'budgets' }[] = [
  { id: 'import-statement', label: 'Import statement', icon: 'upload' },
  { id: 'view-budgets', label: 'View budgets', icon: 'budgets' },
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

  navigation.navigate('Budgets');
}
