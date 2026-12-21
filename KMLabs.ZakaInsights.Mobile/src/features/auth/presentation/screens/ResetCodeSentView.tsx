import { SuccessFeedback } from '../../../../shared/feedback/SuccessFeedback';
import { Text, View } from 'react-native';
import { useNavigation, useRoute, RouteProp } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { PasswordRecoveryHeader } from '../components/PasswordRecoveryHeader';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useResetCodeSentViewModel } from '../../viewmodels/useResetCodeSentViewModel';

export function ResetCodeSentView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'ResetCodeSent'>>();
  const viewModel = useResetCodeSentViewModel({ email: route.params.email, navigation });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode}>
      <PasswordRecoveryHeader
        colors={colors}
        icon="mail"
        title="Check your inbox"
        description={'If an account matches ' + viewModel.maskedEmail + ', you’ll receive a reset code.'}
        onBack={viewModel.changeEmail}
        busy={viewModel.isBusy}
      />
      <View style={styles.form}>
        {viewModel.feedback ? (
          <FeedbackNotice title={viewModel.feedback.title} message={viewModel.feedback.message} compact />
        ) : null}
        {viewModel.notice ? <SuccessFeedback title="Code requested" message={viewModel.notice} /> : null}
        <ActionButton label="Enter reset code" disabled={viewModel.isBusy} onPress={viewModel.openResetPassword} />
        <ActionButton
          label={viewModel.operation === 'open-email' ? 'Opening email…' : 'Open email app'}
          icon="mail"
          variant="secondary"
          busy={viewModel.operation === 'open-email'}
          disabled={viewModel.isBusy}
          onPress={() => { void viewModel.openEmail(); }}
        />
        <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm }}>
          <ActionButton
            label={viewModel.operation === 'request-code' ? 'Requesting code…' : 'Resend code'}
            variant="text"
            busy={viewModel.operation === 'request-code'}
            disabled={viewModel.isBusy}
            onPress={() => { void viewModel.resend(); }}
          />
          <ActionButton label="Change email" variant="text" disabled={viewModel.isBusy} onPress={viewModel.changeEmail} />
        </View>
        <Text style={[typography.caption, { color: colors.muted }]}>Check your spam folder if you don’t see the email.</Text>
      </View>
    </AuthScreenLayout>
  );
}
