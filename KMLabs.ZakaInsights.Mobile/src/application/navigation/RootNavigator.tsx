import { useCallback, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { View } from 'react-native';
import { SessionActivityProvider } from '../../shared/interaction/SessionActivity';
import { SessionResumeFailure } from './SessionResumeFailure';
import { AccountDeletedView } from '../../features/auth/presentation/screens/AccountDeletedView';
import { useReducedMotion } from '../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../shared/motion/pageTransitionOptions';
import { DarkTheme, DefaultTheme, NavigationContainer, useNavigationContainerRef } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthNavigator, useAuthSessionViewModel } from '../../features/auth';
import { MainTabNavigator } from './MainTabNavigator';
import { InactivityNavigation } from './InactivityNavigation';
import { WorkspacePosition } from './WorkspacePosition';
import { WorkspacePositionContext } from './useWorkspacePosition';
import type { SessionEndReason } from '../../features/auth/services/sessionInactivity';
import { RootStackParamList } from './navigationTypes';
import { useAppTheme } from '../../theme/AppThemeProvider';

const Stack = createNativeStackNavigator<RootStackParamList>();

export function RootNavigator() {
  const reducedMotion = useReducedMotion();
  const navigationRef = useNavigationContainerRef<RootStackParamList>();
  const [inactivityNavigation] = useState(() => new InactivityNavigation());
  const activeWorkspace = useRef<WorkspacePosition>(undefined);
  const captureOnSessionEnd = useCallback((reason: SessionEndReason, accountId: string) => {
    inactivityNavigation.capture(reason, accountId, navigationRef.getRootState(), activeWorkspace.current);
  }, [inactivityNavigation, navigationRef]);
  const authSessionViewModel = useAuthSessionViewModel(captureOnSessionEnd);
  const accountId = authSessionViewModel.session?.profile.id;
  const workspace = useMemo(() => accountId === undefined ? undefined
    : inactivityNavigation.workspaceForAccount(accountId) ?? new WorkspacePosition(), [accountId, inactivityNavigation]);
  useLayoutEffect(() => { activeWorkspace.current = workspace; }, [workspace]);
  const { colors, themeMode } = useAppTheme();
  const navigationTheme = themeMode === 'dark' ? DarkTheme : DefaultTheme;

  return (
    <NavigationContainer
      key={authSessionViewModel.isAuthenticated ? 'signed-in' : 'signed-out'}
      ref={navigationRef}
      initialState={inactivityNavigation.forAccount(accountId)}
      onStateChange={(state) => { if (state) workspace?.retainRoutes(state); }}
      onReady={() => { if (accountId !== undefined) inactivityNavigation.clear(); }}
      theme={{
        ...navigationTheme,
        colors: {
          ...navigationTheme.colors,
          background: colors.background,
          card: colors.solidSurface,
          border: colors.softBorder,
          notification: colors.action,
          primary: colors.action,
          text: colors.text,
        },
      }}
    >
      <Stack.Navigator screenOptions={pageTransitionOptions(reducedMotion)}>
        {authSessionViewModel.isAuthenticated && authSessionViewModel.session ? (
          <Stack.Screen name="Main">
            {() => (
              <WorkspacePositionContext.Provider value={workspace}>
                <SessionActivityProvider record={authSessionViewModel.recordInteraction}>
                  <View style={{ flex: 1 }}
                    onStartShouldSetResponderCapture={() => { authSessionViewModel.recordInteraction(); return false; }}
                    onTouchEnd={authSessionViewModel.recordInteraction}>
                    <SessionResumeFailure error={authSessionViewModel.resumeError}
                      retrying={authSessionViewModel.resumeBusy} onRetry={authSessionViewModel.retryResume} />
                    <MainTabNavigator onSignOut={authSessionViewModel.signOut}
                      onAccountDeleted={authSessionViewModel.finishAccountDeletion}
                      onProfileSaved={authSessionViewModel.updateProfile} session={authSessionViewModel.session!} />
                  </View>
                </SessionActivityProvider>
              </WorkspacePositionContext.Provider>
            )}
          </Stack.Screen>
        ) : (
          <Stack.Screen name="Auth">
            {() => authSessionViewModel.deletionNotice ? <AccountDeletedView cleanupComplete={authSessionViewModel.deletionNotice.cleanupComplete}
              onContinue={authSessionViewModel.dismissDeletionNotice} /> : (
              <AuthNavigator
                onAuthenticated={authSessionViewModel.authenticate}
                policyReady={authSessionViewModel.policyReady}
                prepareStartup={authSessionViewModel.prepareStartup}
                onSplashComplete={authSessionViewModel.completeSplash}
                signInNotice={authSessionViewModel.signInNotice}
                skipStartup={authSessionViewModel.showWelcomeAfterSignOut}
              />
            )}
          </Stack.Screen>
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}
