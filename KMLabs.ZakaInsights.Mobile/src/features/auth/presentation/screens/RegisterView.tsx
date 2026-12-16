import { PrivacyPolicyLink } from '../../../../shared/privacy/PrivacyPolicyLink';
import { ScreenHeading } from '../../../../shared/components/ScreenHeading';
import { AuthLinkPrompt } from '../components/AuthLinkPrompt';
import { useRef, useState } from 'react';
import { StyleSheet, Text, TextInput, View, useWindowDimensions } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextField } from '../../../../shared/components/TextField';
import { spacing } from '../../../../theme/layoutTokens';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { LoginHeader } from '../components/LoginHeader';
import { PasswordVisibilityButton } from '../components/PasswordVisibilityButton';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { RegistrationField } from '../../models/RegistrationForm';
import { nextRegistrationField } from '../../services/RegistrationSubmission';
import { useGoogleAuth } from '../../viewmodels/useGoogleAuth';
import { useGoogleAuthAvailability } from '../../viewmodels/useGoogleAuthAvailability';
import { useRegisterViewModel } from '../../viewmodels/useRegisterViewModel';

export function RegisterView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useRegisterViewModel({ navigation, onAuthenticated });
  const googleAuth = useGoogleAuth();
  const googleEnabled = useGoogleAuthAvailability();
  const { width, fontScale } = useWindowDimensions();
  const stackNames = width < 360 || fontScale > 1.3;
  const surnameInput = useRef<TextInput>(null);
  const emailInput = useRef<TextInput>(null);
  const passwordInput = useRef<TextInput>(null);
  const confirmInput = useRef<TextInput>(null);
  const nameInput = useRef<TextInput>(null);
  const googleActive = useRef(false);
  const [googleBusy, setGoogleBusy] = useState(false);
  const busy = viewModel.isBusy || googleBusy;

  const inputs = {
    name: nameInput,
    surname: surnameInput,
    email: emailInput,
    password: passwordInput,
    confirmPassword: confirmInput,
  };

  function focusNext(field: RegistrationField) {
    const next = nextRegistrationField(field);
    if (next) {
      inputs[next].current?.focus();
    }
  }

  async function submit() {
    if (googleActive.current || viewModel.isBusy) {
      return;
    }

    const invalidField: RegistrationField | null = await viewModel.submit();
    if (invalidField) {
      inputs[invalidField].current?.focus();
    }
  }

  async function registerWithGoogle() {
    if (!googleEnabled || googleActive.current || viewModel.isBusy) {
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
        await viewModel.registerWithGoogle(response.params.id_token || response.authentication?.idToken || '');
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
      <LoginHeader colors={colors} onBack={viewModel.goBack} disabled={busy} />
      <ScreenHeading title="Create an account" description="Enter your name and email address to get started." />
      <View style={local.form}>
        <View style={[local.names, stackNames && local.stacked]}>
          <View style={[local.column, stackNames && local.fullWidth]}>
            <TextField
              inputRef={nameInput}
              autoCapitalize="words"
              autoComplete="given-name"
              textContentType="givenName"
              label="First name"
              placeholder="First name"
              value={viewModel.name}
              error={viewModel.errors.name}
              editable={!busy}
              onChangeText={(value) => viewModel.setField('name', value)}
              returnKeyType="next"
              submitBehavior="submit"
              onSubmitEditing={() => focusNext('name')}
            />
          </View>
          <View style={[local.column, stackNames && local.fullWidth]}>
            <TextField
              inputRef={surnameInput}
              autoCapitalize="words"
              autoComplete="family-name"
              textContentType="familyName"
              label="Surname"
              placeholder="Surname"
              value={viewModel.surname}
              error={viewModel.errors.surname}
              editable={!busy}
              onChangeText={(value) => viewModel.setField('surname', value)}
              returnKeyType="next"
              submitBehavior="submit"
              onSubmitEditing={() => focusNext('surname')}
            />
          </View>
        </View>
        <TextField
          inputRef={emailInput}
          autoCapitalize="none"
          autoComplete="email"
          autoCorrect={false}
          textContentType="emailAddress"
          keyboardType="email-address"
          label="Email"
          placeholder="Your email"
          value={viewModel.email}
          error={viewModel.errors.email}
          editable={!busy}
          onChangeText={(value) => viewModel.setField('email', value)}
          returnKeyType="next"
          submitBehavior="submit"
          onSubmitEditing={() => focusNext('email')}
        />
        <TextField
          inputRef={passwordInput}
          autoCapitalize="none"
          autoComplete="new-password"
          textContentType="newPassword"
          label="Password"
          placeholder="At least 8 characters"
          value={viewModel.password}
          error={viewModel.errors.password}
          editable={!busy}
          secureTextEntry={!viewModel.isPasswordVisible}
          onChangeText={(value) => viewModel.setField('password', value)}
          returnKeyType="next"
          submitBehavior="submit"
          onSubmitEditing={() => focusNext('password')}
          trailing={<PasswordVisibilityButton color={colors.muted} visible={viewModel.isPasswordVisible} onPress={viewModel.togglePasswordVisibility} />}
        />
        <TextField
          inputRef={confirmInput}
          autoCapitalize="none"
          autoComplete="new-password"
          textContentType="newPassword"
          label="Confirm password"
          placeholder="Repeat your password"
          value={viewModel.confirmPassword}
          error={viewModel.errors.confirmPassword}
          editable={!busy}
          secureTextEntry={!viewModel.isConfirmPasswordVisible}
          onChangeText={(value) => viewModel.setField('confirmPassword', value)}
          returnKeyType="done"
          submitBehavior="submit"
          onSubmitEditing={() => { void submit(); }}
          trailing={<PasswordVisibilityButton color={colors.muted} visible={viewModel.isConfirmPasswordVisible} onPress={viewModel.toggleConfirmPasswordVisibility} subject="confirm password" />}
        />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <ActionButton
          label={viewModel.isBusy && !googleBusy ? 'Creating account...' : 'Create account'}
          busy={viewModel.isBusy && !googleBusy}
          disabled={googleBusy || !viewModel.canSubmit}
          onPress={() => { void submit(); }}
        />
        {googleEnabled ? (
          <View>
            <ActionButton
              label="Continue with Google"
              variant="secondary"
              busy={googleBusy}
              disabled={viewModel.isBusy || (googleAuth.isConfigured && !googleAuth.isReady)}
              onPress={() => { void registerWithGoogle(); }}
            />
            {!googleBusy ? <Text accessibilityElementsHidden importantForAccessibility="no" pointerEvents="none" style={local.googleMark}>G</Text> : null}
          </View>
        ) : null}
        <PrivacyPolicyLink registration />
      </View>
      <AuthLinkPrompt prompt="Already have an account?" label="Sign in" disabled={busy} onPress={viewModel.goToLogin} />
    </AuthScreenLayout>
  );
}

const local = StyleSheet.create({
  form: { gap: spacing.md, marginTop: spacing.xl },
  names: { flexDirection: 'row', gap: spacing.md },
  stacked: { flexDirection: 'column' },
  column: { flex: 1, minWidth: 0 },
  fullWidth: { flex: 0, width: '100%' },
  googleMark: { color: '#4285F4', fontSize: 19, fontWeight: '800', left: spacing.lg, position: 'absolute', top: 10 },
});
