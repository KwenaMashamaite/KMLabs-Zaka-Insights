import { View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { PasswordRecoveryHeader } from '../components/PasswordRecoveryHeader';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useForgotPasswordViewModel } from '../../viewmodels/useForgotPasswordViewModel';

export function ForgotPasswordView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useForgotPasswordViewModel(navigation);

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
      <PasswordRecoveryHeader
        colors={colors}
        styles={styles}
        icon="lock"
        title="Reset your password"
        subtitle="Enter the email you use to sign in. We’ll send instructions if an account matches."
        onBack={viewModel.goBack}
        busy={viewModel.isBusy}
      />
      <View style={styles.form}>
        <TextField
          autoCapitalize="none"
          autoComplete="email"
          autoCorrect={false}
          editable={!viewModel.isBusy}
          error={viewModel.emailError}
          keyboardType="email-address"
          label="Email"
          onChangeText={viewModel.setEmail}
          onSubmitEditing={() => { if (!viewModel.isBusy) { void viewModel.submit(); } }}
          placeholder="you@example.com"
          returnKeyType="go"
          textContentType="emailAddress"
          value={viewModel.email}
        />
        {viewModel.feedback ? (
          <FeedbackNotice title={viewModel.feedback.title} message={viewModel.feedback.message} compact />
        ) : null}
        <ActionButton
          label={viewModel.isBusy ? 'Sending code…' : 'Send reset code'}
          busy={viewModel.isBusy}
          disabled={!viewModel.email.trim()}
          onPress={() => { void viewModel.submit(); }}
        />
        <ActionButton label="Back to sign in" variant="text" disabled={viewModel.isBusy} onPress={viewModel.goBack} />
      </View>
    </AuthScreenLayout>
  );
}
