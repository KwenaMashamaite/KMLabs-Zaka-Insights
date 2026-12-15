import { BottomTabBarProps } from '@react-navigation/bottom-tabs';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MoreMenuOptionId } from '../../features/more/models/MoreMenuOption';
import { moreMenuOptions } from '../../features/more/models/moreMenuOptions';
import { MoreMenu } from '../../features/more/presentation/components/MoreMenu';
import { BottomTabIcon, BottomTabIconName } from '../../shared/components/BottomTabIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { AppColors } from '../../theme/appTheme';
import { radius, spacing } from '../../theme/layoutTokens';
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
  onSelectMoreOption: (option: MoreMenuOptionId) => void;
}

export function MainTabBar({ descriptors, isMoreMenuOpen, navigation, onCloseMore, onMorePress, onSelectMoreOption, state }: MainTabBarProps) {
  const { colors } = useAppTheme();
  const insets = useSafeAreaInsets();
  const styles = createStyles(colors, insets);
  const focusedKey = getFocusedTabKey(state);

  const handleMoreOption = (option: MoreMenuOptionId) => {
    onSelectMoreOption(option);

    if (option === 'uploads') {
      navigation.navigate('More', { screen: 'Uploads' });
    }

    if (option === 'salary') {
      navigation.navigate('More', { screen: 'Salary' });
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
              style={styles.item}
            >
              <View style={[styles.iconContainer, isFocused && styles.selectedIcon]}>
                <BottomTabIcon color={isFocused ? colors.tabSelectedIcon : colors.muted} name={iconNames[routeName]} size={20} />
              </View>
              <Text
                adjustsFontSizeToFit
                maxFontSizeMultiplier={1.4}
                minimumFontScale={0.8}
                numberOfLines={1}
                style={[styles.label, isFocused && styles.selectedLabel]}
              >
                {label}
              </Text>
            </Pressable>
          );
        })}
      </View>
      <MoreMenu
        activeOption={state.routes[state.index]?.name === 'More' ? 'uploads' : undefined}
        onClose={onCloseMore}
        onSelect={handleMoreOption}
        options={moreMenuOptions}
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
    item: {
      alignItems: 'center',
      flex: 1,
      gap: 2,
      justifyContent: 'center',
      minHeight: 52,
      minWidth: 0,
      paddingHorizontal: 2,
    },
    iconContainer: {
      alignItems: 'center',
      borderRadius: radius.round,
      height: 28,
      justifyContent: 'center',
      maxWidth: '100%',
      width: 46,
    },
    selectedIcon: { backgroundColor: colors.tabSelectedSurface },
    label: {
      color: colors.muted,
      fontSize: 11,
      fontWeight: '500',
      includeFontPadding: false,
      textAlign: 'center',
      width: '100%',
    },
    selectedLabel: { color: colors.text, fontWeight: '700' },
  });
}