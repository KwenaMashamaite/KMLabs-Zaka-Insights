import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextField } from '../../../../shared/components/TextField';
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
        <TextField autoCapitalize="none" autoCorrect={false} keyboardType="email-address" label="Email" onChangeText={viewModel.setEmail} placeholder="you@example.com" value={viewModel.email} />
        <TextField
          label="Password"
          onChangeText={viewModel.setPassword}
          placeholder="Your password"
          secureTextEntry={!viewModel.isPasswordVisible}
          value={viewModel.password}
          trailing={
            <ActionButton
              accessibilityLabel={viewModel.isPasswordVisible ? 'Hide password' : 'Show password'}
              label={viewModel.isPasswordVisible ? 'HIDE' : 'SHOW'}
              onPress={viewModel.togglePasswordVisibility}
              style={{ minHeight: 44, paddingHorizontal: 4 }}
              variant="text"
            />
          }
        />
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
        <ActionButton busy={viewModel.isBusy} label={viewModel.isBusy ? 'Signing in...' : 'Sign in'} onPress={() => { void viewModel.submit(); }} />
        <View style={styles.dividerRow}><View style={styles.divider} /><Text style={styles.dividerText}>OR</Text><View style={styles.divider} /></View>
        <ActionButton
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
          variant="secondary"
        />
      </View>
      <Text style={[styles.footerText, { marginTop: 26 }]}>New to ZakaInsights? <Text onPress={viewModel.goToRegister} style={styles.footerLink}>Create an account</Text></Text>
    </AuthScreenLayout>
  );
}
