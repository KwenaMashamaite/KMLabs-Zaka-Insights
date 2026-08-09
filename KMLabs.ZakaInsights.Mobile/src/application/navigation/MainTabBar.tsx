import { BottomTabBarProps } from '@react-navigation/bottom-tabs';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { MoreMenuOptionId } from '../../features/more/models/MoreMenuOption';
import { moreMenuOptions } from '../../features/more/models/moreMenuOptions';
import { MoreMenu } from '../../features/more/presentation/components/MoreMenu';
import { BottomTabIcon, BottomTabIconName } from '../../shared/components/BottomTabIcon';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { AppColors } from '../../theme/appTheme';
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
  const styles = createStyles(colors, insets.bottom);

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
        {state.routes.map((route, index) => {
        const routeName = route.name as keyof MainTabParamList;
        const isFocused = state.index === index;
        const options = descriptors[route.key].options;
        const label = typeof options.tabBarLabel === 'string' ? options.tabBarLabel : labels[routeName];

        const onPress = () => {
          if (routeName === 'More') {
            onMorePress();
            return;
          }

          const event = navigation.emit({
            canPreventDefault: true,
            target: route.key,
            type: 'tabPress',
          });

          if (!isFocused && !event.defaultPrevented) {
            navigation.navigate(route.name, route.params);
          }
        };

          return (
            <Pressable
              accessibilityLabel={options.tabBarAccessibilityLabel ?? label}
              accessibilityRole="tab"
              accessibilityState={isFocused ? { selected: true } : {}}
              key={route.key}
              onPress={onPress}
              style={styles.item}
            >
              <BottomTabIcon color={isFocused ? colors.text : colors.quiet} name={iconNames[routeName]} size={23} />
              <Text style={[styles.label, { color: isFocused ? colors.text : colors.quiet }]}>{label}</Text>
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

function createStyles(colors: AppColors, bottomInset: number) {
  return StyleSheet.create({
    container: {
      alignItems: 'stretch',
      backgroundColor: colors.surface,
      borderTopColor: colors.softBorder,
      borderTopWidth: StyleSheet.hairlineWidth,
      flexDirection: 'row',
      paddingBottom: bottomInset,
      paddingTop: 8,
    },
    item: {
      alignItems: 'center',
      flex: 1,
      gap: 3,
      minHeight: 53,
      paddingHorizontal: 2,
    },
    label: {
      fontSize: 11,
      fontWeight: '700',
    },
  });
}
