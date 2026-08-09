import { useCallback, useMemo, useState } from 'react';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthStackParamList } from '../models/AuthNavigation';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { ForgotPasswordView } from './screens/ForgotPasswordView';
import { LoginView } from './screens/LoginView';
import { RegisterView } from './screens/RegisterView';
import { ResetCodeSentView } from './screens/ResetCodeSentView';
import { ResetPasswordView } from './screens/ResetPasswordView';
import { SplashView } from './screens/SplashView';
import { VerifyEmailView } from './screens/VerifyEmailView';
import { VerifySignInView } from './screens/VerifySignInView';
import { WelcomeView } from './screens/WelcomeView';
import { createAuthStyles } from './authStyles';

const Stack = createNativeStackNavigator<AuthStackParamList>();

interface AuthNavigatorProps {
  onSplashComplete: () => Promise<void>;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export function AuthNavigator({ onSplashComplete, onAuthenticated }: AuthNavigatorProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = useMemo(() => createAuthStyles(colors), [colors]);
  const [splashComplete, setSplashComplete] = useState(false);

  const completeSplash = useCallback(async () => {
    await onSplashComplete();
    setSplashComplete(true);
  }, [onSplashComplete]);

  if (!splashComplete) {
    return <SplashView colors={colors} onComplete={completeSplash} styles={styles} themeMode={themeMode} />;
  }

  return (
    <Stack.Navigator initialRouteName="Welcome" screenOptions={{ headerShown: false }}>
      <Stack.Screen name="Welcome">
        {() => <WelcomeView colors={colors} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="Login">
        {() => <LoginView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="Register">
        {() => <RegisterView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="VerifyEmail">
        {() => <VerifyEmailView colors={colors} onAuthenticated={onAuthenticated} styles={styles} themeMode={themeMode} />}
      </Stack.Screen>
      <Stack.Screen name="VerifySignIn">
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
