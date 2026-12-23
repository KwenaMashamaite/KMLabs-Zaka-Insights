import { BottomTabBarProps } from '@react-navigation/bottom-tabs';
import { AppTabBar, useKeyboardVisible } from 'kmlabs.components.reactnative';
import { View } from 'react-native';
import { MoreMenuAction } from '../../features/more/models/MoreMenuOption';
import { getActiveMoreDestination, getMoreDestinationRoute } from '../../features/more/navigation/moreMenuNavigation';
import { MoreMenu } from '../../features/more/presentation/components/MoreMenu';
import { BottomTabIcon, BottomTabIconName } from '../../shared/components/BottomTabIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { getFocusedTabKey } from './mainTabSelection';
import { MainTabParamList } from './navigationTypes';

const iconNames: Record<keyof MainTabParamList, BottomTabIconName> = {
  Home: 'home',
  Chat: 'chat',
  Transactions: 'transactions',
  Budgets: 'budgets',
  More: 'more',
};

const labels: Record<keyof MainTabParamList, string> = {
  Home: 'Home',
  Chat: 'Chat',
  Transactions: 'Transactions',
  Budgets: 'Budgets',
  More: 'More',
};

interface MainTabBarProps extends BottomTabBarProps {
  isMoreMenuOpen: boolean;
  onCloseMore: () => void;
  onMorePress: () => void;
  onSignOutPress: () => void;
}

export function MainTabBar({ descriptors, isMoreMenuOpen, navigation, onCloseMore, onMorePress, onSignOutPress, state }: MainTabBarProps) {
  const { colors } = useAppTheme();
  const keyboardVisible = useKeyboardVisible();
  const focusedKey = getFocusedTabKey(state);

  const activeDestination = getActiveMoreDestination(state);

  const handleMoreAction = (option: MoreMenuAction) => {
    onCloseMore();

    if (option === 'signout') {
      onSignOutPress();
      return;
    }

    if (option !== activeDestination) {
      const screen = getMoreDestinationRoute(option);
      navigation.navigate('More', screen === 'Savings'
        ? { screen, initial: false, pop: true }
        : { screen, pop: true });
    }
  };

  if (keyboardVisible) return null;

  return (
    <>
      <View style={{ backgroundColor: colors.solidSurface }}>
        <AppTabBar variant="underline" selectedColor={colors.tabSelectedIcon} items={state.routes.map((route) => {
          const routeName = route.name as keyof MainTabParamList;
          const isFocused = focusedKey === route.key;
          const options = descriptors[route.key].options;
          const label = typeof options.tabBarLabel === 'string' ? options.tabBarLabel : labels[routeName];

          const onPress = () => {
            const event = navigation.emit({
              canPreventDefault: true,
              target: route.key,
              type: 'tabPress',
            });

            if (event.defaultPrevented) {
              return;
            }

            if (routeName === 'More') {
              onMorePress();
            } else if (!isFocused) {
              navigation.navigate(route.name, route.params);
            }
          };

          return {
            key: route.key,
            label,
            selected: isFocused,
            accessibilityLabel: options.tabBarAccessibilityLabel ?? label,
            onPress,
            onLongPress: () => navigation.emit({ target: route.key, type: 'tabLongPress' }),
            renderIcon: (_color, size) => <BottomTabIcon name={iconNames[routeName]} size={size} />,
          };
        })} />
      </View>
      <MoreMenu
        activeOption={activeDestination}
        onClose={onCloseMore}
        onSelect={handleMoreAction}
        visible={isMoreMenuOpen}
      />
    </>
  );
}
