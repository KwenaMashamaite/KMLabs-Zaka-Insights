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
  Transactions: 'transactions',
  Budgets: 'budgets',
  Savings: 'savings',
  More: 'more',
};

const labels: Record<keyof MainTabParamList, string> = {
  Home: 'Home',
  Transactions: 'Transactions',
  Budgets: 'Budgets',
  Savings: 'Savings',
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
      navigation.navigate('More', { screen: getMoreDestinationRoute(option), pop: true });
    }
  };

  return (
    <>
      <View style={[styles.container, stacked && styles.wrappedContainer]}>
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
              style={[styles.item, routeName === 'Transactions' && styles.wideItem, stacked && styles.wrappedItem]}
            >
              <View style={[styles.iconContainer, isFocused && styles.selectedIcon]}>
                <BottomTabIcon color={isFocused ? colors.tabSelectedIcon : colors.muted} name={iconNames[routeName]} size={20} />
              </View>
              <Text
                style={[styles.label, isFocused && styles.selectedLabel]}
              >
                {label}
              </Text>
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
      paddingBottom: Math.max(insets.bottom, spacing.xs),
      paddingLeft: insets.left,
      paddingRight: insets.right,
      paddingTop: spacing.xs,
    },
    wrappedContainer: { flexWrap: 'wrap' },
    item: {
      alignItems: 'center',
      flex: 1,
      gap: 2,
      justifyContent: 'center',
      minHeight: 52,
      minWidth: 0,
      paddingHorizontal: 2,
    },
    wideItem: { flex: 1.5 },
    wrappedItem: { flexBasis: '30%', flexGrow: 1, flexShrink: 1 },
    iconContainer: {
      alignItems: 'center',
      borderRadius: radius.round,
      height: 28,
      justifyContent: 'center',
      maxWidth: '100%',
      width: 46,
    },
    selectedIcon: { backgroundColor: colors.tabSelectedSurface },
    label: { ...typography.compactTab, color: colors.muted, includeFontPadding: false, textAlign: 'center', width: '100%' },
    selectedLabel: { ...typography.compactTabSelected, color: colors.text },
  });
}