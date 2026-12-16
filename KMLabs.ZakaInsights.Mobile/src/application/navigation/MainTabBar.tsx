import { BottomTabBarProps } from '@react-navigation/bottom-tabs';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MoreMenuAction } from '../../features/more/models/MoreMenuOption';
import { getActiveMoreDestination, getMoreDestinationRoute } from '../../features/more/navigation/moreMenuNavigation';
import { MoreMenu } from '../../features/more/presentation/components/MoreMenu';
import { BottomTabIcon, BottomTabIconName } from '../../shared/components/BottomTabIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { AppColors } from '../../theme/appTheme';
import { radius, spacing, typography } from '../../theme/layoutTokens';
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
  const insets = useSafeAreaInsets();
  const { fontScale } = useWindowDimensions();
  const stacked = fontScale >= 1.35;
  const styles = createStyles(colors, insets);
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

  return (
    <>
      <View style={styles.container}>
        {state.routes.map((route) => {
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

          return (
            <Pressable
              accessibilityLabel={options.tabBarAccessibilityLabel ?? label}
              accessibilityRole="tab"
              accessibilityState={{ selected: isFocused }}
              key={route.key}
              onLongPress={() => navigation.emit({ target: route.key, type: 'tabLongPress' })}
              onPress={onPress}
              style={[styles.item, stacked && styles.wrappedItem]}
            >
              <View style={styles.iconContainer}>
                <BottomTabIcon color={isFocused ? colors.tabSelectedIcon : colors.muted} name={iconNames[routeName]} size={20} />
              </View>
              <Text
                style={[styles.label, isFocused && styles.selectedLabel]}
              >
                {label}
              </Text>
              <View accessibilityElementsHidden importantForAccessibility="no" pointerEvents="none"
                style={[styles.indicator, isFocused && styles.activeIndicator]} />
            </Pressable>
          );
        })}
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

function createStyles(colors: AppColors, insets: { bottom: number; left: number; right: number }) {
  return StyleSheet.create({
    container: {
      alignItems: 'stretch',
      backgroundColor: colors.surface,
      borderTopColor: colors.softBorder,
      borderTopWidth: StyleSheet.hairlineWidth,
      flexDirection: 'row',
      flexWrap: 'wrap',
      paddingBottom: Math.max(insets.bottom, spacing.xs),
      paddingLeft: insets.left,
      paddingRight: insets.right,
      paddingTop: spacing.xs,
    },
    item: {
      alignItems: 'center',
      flexGrow: 1,
      flexShrink: 0,
      maxWidth: '100%',
      gap: 2,
      justifyContent: 'center',
      minHeight: 52,
      paddingHorizontal: 2,
    },
    wrappedItem: { minWidth: '30%' },
    iconContainer: {
      alignItems: 'center',
      height: 26,
      justifyContent: 'center',
      maxWidth: '100%',
      width: 42,
    },
    indicator: { width: 24, height: 3, borderRadius: radius.round },
    activeIndicator: { backgroundColor: colors.tabSelectedIcon },
    label: { ...typography.compactTab, color: colors.muted, includeFontPadding: false, textAlign: 'center' },
    selectedLabel: { ...typography.compactTabSelected, color: colors.text },
  });
}
