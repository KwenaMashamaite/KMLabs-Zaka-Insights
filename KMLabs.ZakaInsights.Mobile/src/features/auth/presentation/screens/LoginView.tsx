import { useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextField } from '../../../../shared/components/TextField';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { BiometricSignInToggle } from '../components/BiometricSignInToggle';
import { LoginHeader } from '../components/LoginHeader';
import { PasswordVisibilityButton } from '../components/PasswordVisibilityButton';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useGoogleAuth } from '../../viewmodels/useGoogleAuth';
import { useLoginViewModel } from '../../viewmodels/useLoginViewModel';

export function LoginView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useLoginViewModel({ navigation, onAuthenticated });
  const googleAuth = useGoogleAuth();
  const [googleBusy, setGoogleBusy] = useState(false);
  const googleActive = useRef(false);
  const busy = viewModel.isBusy || googleBusy || !viewModel.isBiometricReady;

  async function signInWithGoogle() {
    if (googleActive.current || viewModel.isBusy || !viewModel.isBiometricReady) {
      return;
    }

    if (!googleAuth.isConfigured) {
      viewModel.continueWithGoogle();
      return;
    }

    googleActive.current = true;
    setGoogleBusy(true);

    try {
      const response = await googleAuth.promptAsync();
      if (response.type === 'success') {
        await viewModel.signInWithGoogle(response.params.id_token || response.authentication?.idToken || '');
      } else if (response.type === 'error') {
        viewModel.reportGoogleFailure();
      }
    } catch {
      viewModel.reportGoogleFailure();
    } finally {
      googleActive.current = false;
      setGoogleBusy(false);
    }
  }

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
      <LoginHeader colors={colors} onBack={viewModel.goBack} />
      <Text accessibilityRole="header" style={styles.title}>Sign in</Text>
      <Text style={styles.subtitle}>Pick up where you left off.</Text>
      <View style={styles.form}>
        <TextField
          autoCapitalize="none"
          autoComplete="username"
          autoCorrect={false}
          editable={!busy}
          keyboardType="email-address"
          label="Email"
          onChangeText={viewModel.setEmail}
          placeholder="you@example.com"
          textContentType="username"
          value={viewModel.email}
        />
        <TextField
          autoCapitalize="none"
          autoComplete="current-password"
          editable={!busy}
          label="Password"
          onChangeText={viewModel.setPassword}
          onSubmitEditing={() => { if (!busy) { void viewModel.submit(); } }}
          placeholder="Your password"
          returnKeyType="go"
          secureTextEntry={!viewModel.isPasswordVisible}
          textContentType="password"
          value={viewModel.password}
          trailing={
            <PasswordVisibilityButton
              color={colors.muted}
              onPress={viewModel.togglePasswordVisibility}
              visible={viewModel.isPasswordVisible}
            />
          }
        />
        <Text
          accessibilityRole="link"
          onPress={busy ? undefined : viewModel.goToForgotPassword}
          style={[styles.link, local.forgot, { color: colors.text }]}
        >
          Forgot password?
        </Text>
        {viewModel.isBiometricAvailable ? (
          <BiometricSignInToggle
            disabled={busy}
            label={viewModel.biometricLabel}
            onToggle={viewModel.setUseBiometricSignIn}
            selected={viewModel.useBiometricSignIn}
          />
        ) : null}
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <ActionButton
          busy={viewModel.isBusy && !googleBusy}
          disabled={googleBusy || !viewModel.isBiometricReady}
          label={viewModel.isBusy && !googleBusy ? 'Signing in...' : 'Sign in'}
          onPress={() => { void viewModel.submit(); }}
        />
        <View style={local.divider}>
          <View style={[local.line, { backgroundColor: colors.softBorder }]} />
          <Text style={[typography.caption, { color: colors.quiet }]}>or</Text>
          <View style={[local.line, { backgroundColor: colors.softBorder }]} />
        </View>
        <View>
          <ActionButton
            busy={googleBusy}
            disabled={viewModel.isBusy || !viewModel.isBiometricReady || (googleAuth.isConfigured && !googleAuth.isReady)}
            label="Continue with Google"
            onPress={() => { void signInWithGoogle(); }}
            variant="secondary"
          />
          {!googleBusy ? <Text accessibilityElementsHidden importantForAccessibility="no" pointerEvents="none" style={local.googleMark}>G</Text> : null}
        </View>
      </View>
      <View style={local.footer}>
        <Text style={[typography.caption, { color: colors.muted }]}>New to ZakaInsights?</Text>
        <Text accessibilityRole="link" onPress={busy ? undefined : viewModel.goToRegister} style={[styles.footerLink, local.register, { color: colors.text }]}>
          Create an account
        </Text>
      </View>
    </AuthScreenLayout>
  );
}

const local = StyleSheet.create({
  forgot: { alignSelf: 'flex-end', marginTop: -spacing.sm },
  divider: { alignItems: 'center', flexDirection: 'row', gap: spacing.md },
  line: { flex: 1, height: 1 },
  googleMark: { color: '#4285F4', fontSize: 19, fontWeight: '900', left: spacing.lg, position: 'absolute', top: 10 },
  footer: { alignItems: 'center', gap: spacing.xs, marginTop: spacing.lg },
  register: { ...typography.body, fontWeight: '800' },
});