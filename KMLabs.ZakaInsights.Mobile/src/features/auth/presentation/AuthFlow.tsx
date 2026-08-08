import { useEffect, useMemo, useState } from 'react';
import { AuthViewModel } from '../models/AuthViewModel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { createAuthStyles } from './authStyles';
import { ForgotPasswordView } from './screens/ForgotPasswordView';
import { LoginView } from './screens/LoginView';
import { RegisterView } from './screens/RegisterView';
import { ResetCodeSentView } from './screens/ResetCodeSentView';
import { ResetPasswordView } from './screens/ResetPasswordView';
import { SplashView } from './screens/SplashView';
import { VerifyEmailView } from './screens/VerifyEmailView';
import { VerifySignInView } from './screens/VerifySignInView';
import { WelcomeView } from './screens/WelcomeView';
import { useGoogleAuth } from '../viewmodels/useGoogleAuth';

interface AuthFlowProps {
  viewModel: AuthViewModel;
}

export function AuthFlow({ viewModel }: AuthFlowProps) {
  const { colors, themeMode, toggleTheme } = useAppTheme();
  const styles = useMemo(() => createAuthStyles(colors), [colors]);
  const googleAuth = useGoogleAuth();
  const [googleIntent, setGoogleIntent] = useState<'login' | 'register' | null>(null);
  const screenProps = { colors, styles, viewModel, themeMode, toggleTheme };

  useEffect(() => {
    if (googleAuth.idToken && googleIntent) {
      const intent = googleIntent;
      setGoogleIntent(null);
      void (intent === 'login'
        ? viewModel.signInWithGoogle(googleAuth.idToken)
        : viewModel.registerWithGoogle(googleAuth.idToken));
    }
  }, [googleAuth.idToken, googleIntent, viewModel.registerWithGoogle, viewModel.signInWithGoogle]);

  switch (viewModel.screen) {
    case 'splash':
      return <SplashView {...screenProps} />;
    case 'welcome':
      return <WelcomeView {...screenProps} />;
    case 'login':
      return (
        <LoginView
          {...screenProps}
          googleConfigured={googleAuth.isConfigured}
          googleReady={googleAuth.isReady}
          onGoogleSignIn={() => {
            if (!googleAuth.isConfigured) {
              viewModel.continueWithGoogle();
              return;
            }

            setGoogleIntent('login');
            void googleAuth.promptAsync();
          }}
        />
      );
    case 'register':
      return (
        <RegisterView
          {...screenProps}
          googleConfigured={googleAuth.isConfigured}
          googleReady={googleAuth.isReady}
          onGoogleRegister={() => {
            if (!googleAuth.isConfigured) {
              viewModel.continueWithGoogle();
              return;
            }

            setGoogleIntent('register');
            void googleAuth.promptAsync();
          }}
        />
      );
    case 'emailOtp':
      return <VerifyEmailView {...screenProps} />;
    case 'signInOtp':
      return <VerifySignInView {...screenProps} />;
    case 'forgotPassword':
      return <ForgotPasswordView {...screenProps} />;
    case 'resetCodeSent':
      return <ResetCodeSentView {...screenProps} />;
    case 'resetPassword':
      return <ResetPasswordView {...screenProps} />;
  }
}
