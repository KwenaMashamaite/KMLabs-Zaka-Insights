import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { useMemo } from 'react';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import type { AuthSessionActivator } from '../models/AuthApiTypes';
import { AuthStackParamList } from '../models/AuthNavigation';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { ForgotPasswordView } from './screens/ForgotPasswordView';
import { LoginView } from './screens/LoginView';
import { IntroView } from './screens/IntroView';
import { RegisterView } from './screens/RegisterView';
import { ResetCodeSentView } from './screens/ResetCodeSentView';
import { ResetPasswordView } from './screens/ResetPasswordView';
import { SplashView } from './screens/SplashView';
import { StartupErrorView } from './screens/StartupErrorView';
import { BiometricStartupView } from './screens/BiometricStartupView';
import { VerifyEmailView } from './screens/VerifyEmailView';
import { VerifySignInView } from './screens/VerifySignInView';
import { WelcomeView } from './screens/WelcomeView';
import { createAuthStyles } from './authStyles';
import { useAuthStartupViewModel } from '../viewmodels/useAuthStartupViewModel';

const Stack = createNativeStackNavigator<AuthStackParamList>();

interface AuthNavigatorProps {
  onSplashComplete: (biometricEmail?: string) => Promise<boolean>;
  signInNotice?: string;
  onAuthenticated: AuthSessionActivator;
  skipStartup: boolean;
  policyReady: boolean;
  prepareStartup: () => Promise<boolean>;
}

export function AuthNavigator({ onSplashComplete, onAuthenticated, skipStartup, signInNotice, policyReady, prepareStartup }: AuthNavigatorProps) {
  const reducedMotion = useReducedMotion();
  const { colors, themeMode } = useAppTheme();
  const styles = useMemo(() => createAuthStyles(colors), [colors]);
  const startupViewModel = useAuthStartupViewModel({ onSplashComplete, skipStartup, policyReady, prepareStartup });

  if (!signInNotice && startupViewModel.phase === 'splash') {
    return <SplashView colors={colors} onComplete={startupViewModel.completeSplash} styles={styles} themeMode={themeMode} />;
  }

  if (!signInNotice && startupViewModel.phase === 'error') {
    return <StartupErrorView colors={colors} styles={styles} themeMode={themeMode} onRetry={startupViewModel.retryStartup} reason={startupViewModel.errorReason} error={startupViewModel.error} />;
  }

  if (!signInNotice && startupViewModel.phase === 'biometric') {
    return (
      <BiometricStartupView
        colors={colors}
        onAuthenticated={onAuthenticated}
        onCancelled={startupViewModel.continueWithPassword}
        onRestoreSession={onSplashComplete}
        onFailure={startupViewModel.showBiometricFailure}
        onVerificationRequired={(params) => startupViewModel.continueToVerification({ name: 'VerifySignIn', params })}
        styles={styles}
        themeMode={themeMode}
      />
    );
  }

  return (
    <Stack.Navigator initialRouteName={signInNotice ? 'Login' : startupViewModel.initialRoute.name} screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen
        name="Intro"
        initialParams={startupViewModel.initialRoute.name === 'Intro' ? startupViewModel.initialRoute.params : undefined}
      >
        {({ route }) => <IntroView colors={colors} styles={styles} themeMode={themeMode} destination={route.params.destination} />}
      </Stack.Screen>
      <Stack.Screen name="Welcome">
        {() => <WelcomeView colors={colors} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="Login">
        {() => <LoginView colors={colors} signInNotice={signInNotice} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="Register">
        {() => <RegisterView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="VerifyEmail">
        {() => <VerifyEmailView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen
        initialParams={startupViewModel.initialRoute.name === 'VerifySignIn' ? startupViewModel.initialRoute.params : undefined}
        name="VerifySignIn"
      >
        {() => <VerifySignInView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="ForgotPassword">
        {() => <ForgotPasswordView colors={colors} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="ResetCodeSent">
        {() => <ResetCodeSentView colors={colors} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="ResetPassword">
        {() => <ResetPasswordView colors={colors} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
