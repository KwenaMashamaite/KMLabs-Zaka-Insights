import { Text, View } from 'react-native';
import { useNavigation, useRoute, RouteProp } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { typography } from '../../../../theme/layoutTokens';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { PasswordRecoveryHeader } from '../components/PasswordRecoveryHeader';
import { PasswordVisibilityButton } from '../components/PasswordVisibilityButton';
import { VerificationCodeInput } from '../components/VerificationCodeInput';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { defaultOtpCodeLength } from '../../viewmodels/authValidation';
import { useResetPasswordViewModel } from '../../viewmodels/useResetPasswordViewModel';

export function ResetPasswordView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'ResetPassword'>>();
  const viewModel = useResetPasswordViewModel({ email: route.params.email, navigation });

  if (viewModel.succeeded) {
    return (
      <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
        <PasswordRecoveryHeader
          colors={colors}
          styles={styles}
          icon="check"
          title="Password updated"
          subtitle="Your new password is ready to use. Sign in to continue."
          onBack={viewModel.goToLogin}
          busy={false}
        />
        <View style={styles.form}>
          <ActionButton label="Back to sign in" onPress={viewModel.goToLogin} />
        </View>
      </AuthScreenLayout>
    );
  }

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
      <PasswordRecoveryHeader
        colors={colors}
        styles={styles}
        icon="lock"
        title="Set a new password"
        subtitle={'Resetting the password for ' + viewModel.maskedEmail + '.'}
        onBack={viewModel.goBack}
        busy={viewModel.isBusy}
      />
      <View style={styles.form}>
        <VerificationCodeInput
          autoFocus={false}
          length={defaultOtpCodeLength}
          value={viewModel.code}
          onChangeText={viewModel.setCode}
          disabled={viewModel.isBusy}
          invalid={viewModel.codeInvalid}
        />
        {viewModel.errors.code ? <FeedbackNotice title="Check the code" message={viewModel.errors.code} compact /> : null}
        <TextField
          autoCapitalize="none"
          autoComplete="new-password"
          autoCorrect={false}
          editable={!viewModel.isBusy}
          error={viewModel.errors.password}
          label="New password"
          onChangeText={viewModel.setPassword}
          placeholder="At least 8 characters"
          secureTextEntry={!viewModel.isPasswordVisible}
          textContentType="newPassword"
          value={viewModel.password}
          trailing={
            <PasswordVisibilityButton
              color={colors.muted}
              visible={viewModel.isPasswordVisible}
              onPress={viewModel.togglePasswordVisibility}
              subject="new password"
            />
          }
        />
        <TextField
          autoCapitalize="none"
          autoComplete="new-password"
          autoCorrect={false}
          editable={!viewModel.isBusy}
          error={viewModel.errors.confirmPassword}
          label="Confirm new password"
          onChangeText={viewModel.setConfirmPassword}
          onSubmitEditing={() => { if (!viewModel.isBusy && viewModel.canSubmit) { void viewModel.submit(); } }}
          placeholder="Repeat your password"
          returnKeyType="go"
          secureTextEntry={!viewModel.isConfirmPasswordVisible}
          textContentType="newPassword"
          value={viewModel.confirmPassword}
          trailing={
            <PasswordVisibilityButton
              color={colors.muted}
              visible={viewModel.isConfirmPasswordVisible}
              onPress={viewModel.toggleConfirmPasswordVisibility}
              subject="confirmed password"
            />
          }
        />
        {viewModel.feedback ? (
          <FeedbackNotice title={viewModel.feedback.title} message={viewModel.feedback.message} compact />
        ) : null}
        {viewModel.notice ? <FeedbackNotice title="Code requested" message={viewModel.notice} tone="success" compact /> : null}
        <ActionButton
          label={viewModel.operation === 'reset-password' ? 'Updating password…' : 'Update password'}
          busy={viewModel.operation === 'reset-password'}
          disabled={viewModel.isBusy || !viewModel.canSubmit}
          onPress={() => { void viewModel.submit(); }}
        />
        <ActionButton
          label={viewModel.operation === 'request-code' ? 'Requesting code…' : 'Request a new code'}
          variant="text"
          busy={viewModel.operation === 'request-code'}
          disabled={viewModel.isBusy}
          onPress={() => { void viewModel.requestNewCode(); }}
        />
        <Text style={[typography.caption, { color: colors.muted }]}>Use at least 8 characters with letters and numbers.</Text>
      </View>
    </AuthScreenLayout>
  );
}
