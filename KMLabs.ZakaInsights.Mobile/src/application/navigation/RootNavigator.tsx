import { DarkTheme, DefaultTheme, NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthViewModel } from '../../features/auth/models/AuthViewModel';
import { AuthFlow } from '../../features/auth';
import { MainTabNavigator } from './MainTabNavigator';
import { RootStackParamList } from './navigationTypes';
import { useAppTheme } from '../../theme/AppThemeProvider';

const Stack = createNativeStackNavigator<RootStackParamList>();

interface RootNavigatorProps {
  authViewModel: AuthViewModel;
}

export function RootNavigator({ authViewModel }: RootNavigatorProps) {
  const { colors, themeMode } = useAppTheme();
  const navigationTheme = themeMode === 'dark' ? DarkTheme : DefaultTheme;

  return (
    <NavigationContainer
      theme={{
        ...navigationTheme,
        colors: {
          ...navigationTheme.colors,
          background: colors.background,
          card: colors.surface,
          border: colors.softBorder,
          notification: colors.action,
          primary: colors.action,
          text: colors.text,
        },
      }}
    >
      <Stack.Navigator key={authViewModel.isAuthenticated ? 'signed-in' : 'signed-out'} screenOptions={{ headerShown: false }}>
        {authViewModel.isAuthenticated && authViewModel.session ? (
          <Stack.Screen name="Main">
            {() => <MainTabNavigator session={authViewModel.session!} />}
          </Stack.Screen>
        ) : (
          <Stack.Screen name="Auth">
            {() => <AuthFlow viewModel={authViewModel} />}
          </Stack.Screen>
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}
