import { AccountDeletedView } from '../../features/auth/presentation/screens/AccountDeletedView';
import { useReducedMotion } from '../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../shared/motion/pageTransitionOptions';
import { DarkTheme, DefaultTheme, NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthNavigator, useAuthSessionViewModel } from '../../features/auth';
import { MainTabNavigator } from './MainTabNavigator';
import { RootStackParamList } from './navigationTypes';
import { useAppTheme } from '../../theme/AppThemeProvider';

const Stack = createNativeStackNavigator<RootStackParamList>();

export function RootNavigator() {
  const reducedMotion = useReducedMotion();
  const authSessionViewModel = useAuthSessionViewModel();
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
      <Stack.Navigator key={authSessionViewModel.isAuthenticated ? 'signed-in' : 'signed-out'} screenOptions={pageTransitionOptions(reducedMotion)}>
        {authSessionViewModel.isAuthenticated && authSessionViewModel.session ? (
          <Stack.Screen name="Main">
            {() => <MainTabNavigator onSignOut={authSessionViewModel.signOut} onAccountDeleted={authSessionViewModel.finishAccountDeletion} onProfileSaved={authSessionViewModel.updateProfile} session={authSessionViewModel.session!} />}
          </Stack.Screen>
        ) : (
          <Stack.Screen name="Auth">
            {() => authSessionViewModel.deletionNotice ? <AccountDeletedView cleanupComplete={authSessionViewModel.deletionNotice.cleanupComplete}
              onContinue={authSessionViewModel.dismissDeletionNotice} /> : (
              <AuthNavigator
                onAuthenticated={authSessionViewModel.authenticate}
                onSplashComplete={authSessionViewModel.completeSplash}
                skipStartup={authSessionViewModel.showWelcomeAfterSignOut}
              />
            )}
          </Stack.Screen>
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}
