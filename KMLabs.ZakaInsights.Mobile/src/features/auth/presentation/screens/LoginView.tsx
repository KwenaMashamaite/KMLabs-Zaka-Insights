import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { BiometricSignInToggle } from '../components/BiometricSignInToggle';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useGoogleAuth } from '../../viewmodels/useGoogleAuth';
import { useLoginViewModel } from '../../viewmodels/useLoginViewModel';

export function LoginView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useLoginViewModel({ navigation, onAuthenticated });
  const googleAuth = useGoogleAuth();
  const [googleIntent, setGoogleIntent] = useState(false);

  useEffect(() => {
    if (googleAuth.idToken && googleIntent) {
      setGoogleIntent(false);
      void viewModel.signInWithGoogle(googleAuth.idToken);
    }
  }, [googleAuth.idToken, googleIntent, viewModel.signInWithGoogle]);

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <Text style={styles.title}>Welcome back.</Text>
      <Text style={styles.subtitle}>Sign in to continue to your money workspace.</Text>
      <View style={styles.form}>
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="Password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="Your password" secureTextEntry styles={styles} value={viewModel.password} />
        {viewModel.isBiometricAvailable ? (
          <BiometricSignInToggle
            label={viewModel.biometricLabel}
            onToggle={() => viewModel.setUseBiometricSignIn(!viewModel.useBiometricSignIn)}
            selected={viewModel.useBiometricSignIn}
            styles={styles}
          />
        ) : null}
        <View style={styles.inlineActions}>
          <Text />
          <Text accessibilityRole="link" onPress={viewModel.goToForgotPassword} style={styles.mutedLink}>Forgot password?</Text>
        </View>
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Signing in...' : 'Sign in'} onPress={() => { void viewModel.submit(); }} styles={styles} />
        <View style={styles.dividerRow}><View style={styles.divider} /><Text style={styles.dividerText}>OR</Text><View style={styles.divider} /></View>
        <AuthButton
          colors={colors}
          disabled={viewModel.isBusy || (googleAuth.isConfigured && !googleAuth.isReady)}
          label="Continue with Google"
          onPress={() => {
            if (!googleAuth.isConfigured) {
              viewModel.continueWithGoogle();
              return;
            }

            setGoogleIntent(true);
            void googleAuth.promptAsync();
          }}
          styles={styles}
          variant="secondary"
        />
      </View>
      <Text style={[styles.footerText, { marginTop: 26 }]}>New to ZakaInsights? <Text onPress={viewModel.goToRegister} style={styles.footerLink}>Create an account</Text></Text>
    </AuthScreenLayout>
  );
}
