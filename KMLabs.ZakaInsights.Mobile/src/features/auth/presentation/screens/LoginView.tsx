import { ScreenHeading } from '../../../../shared/components/ScreenHeading';
import { useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextLink } from '../../../../shared/components/TextLink';
import { AuthLinkPrompt } from '../components/AuthLinkPrompt';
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
import { useGoogleAuthAvailability } from '../../viewmodels/useGoogleAuthAvailability';
import { useLoginViewModel } from '../../viewmodels/useLoginViewModel';

export function LoginView({ colors, styles, themeMode, onAuthenticated, signInNotice }: AuthenticatedScreenProps & { signInNotice?: string }) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useLoginViewModel({ navigation, onAuthenticated });
  const googleAuth = useGoogleAuth();
  const googleEnabled = useGoogleAuthAvailability();
  const [googleBusy, setGoogleBusy] = useState(false);
  const googleActive = useRef(false);
  const busy = viewModel.isBusy || googleBusy || !viewModel.isBiometricReady;

  async function signInWithGoogle() {
    if (!googleEnabled || googleActive.current || viewModel.isBusy || !viewModel.isBiometricReady) {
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
      <ScreenHeading title="Sign in" description="Sign in to access your imported records and plans." />
      <View style={styles.form}>
        <AuthMessage message={signInNotice} styles={styles} type="notice" />
        <TextField
          autoCapitalize="none"
          autoComplete="username"
          autoCorrect={false}
          editable={!busy}
          keyboardType="email-address"
          label="Email"
          onChangeText={viewModel.setEmail}
          placeholder="Your email"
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
        <TextLink label="Forgot password?" disabled={busy} onPress={viewModel.goToForgotPassword} style={local.forgot} />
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
        {signInNotice && viewModel.hasSavedBiometricSignIn ? (
          <ActionButton label="Sign in with biometrics" variant="secondary" disabled={busy}
            onPress={() => { void viewModel.signInWithBiometrics(); }} />
        ) : null}
        {googleEnabled ? (
          <>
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
          </>
        ) : null}
      </View>
      <AuthLinkPrompt prompt="New to ZakaInsights?" label="Create an account" disabled={busy} onPress={viewModel.goToRegister} />
    </AuthScreenLayout>
  );
}

const local = StyleSheet.create({
  forgot: { alignSelf: 'flex-end' },
  divider: { alignItems: 'center', flexDirection: 'row', gap: spacing.md },
  line: { flex: 1, height: 1 },
  googleMark: { color: '#4285F4', fontSize: 19, fontWeight: '800', left: spacing.lg, position: 'absolute', top: 10 },
});
