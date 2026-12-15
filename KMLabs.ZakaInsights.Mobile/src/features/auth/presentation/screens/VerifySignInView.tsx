import { Text } from 'react-native';
import { RouteProp, useNavigation, useRoute } from '@react-navigation/native';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { VerificationActions } from '../components/VerificationActions';
import { VerificationForm } from '../components/VerificationForm';
import { VerificationHeader } from '../components/VerificationHeader';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useVerifySignInViewModel } from '../../viewmodels/useVerifySignInViewModel';

export function VerifySignInView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'VerifySignIn'>>();
  const viewModel = useVerifySignInViewModel({ ...route.params, navigation, onAuthenticated });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
      <VerificationHeader
        colors={colors}
        styles={styles}
        title="Confirm it’s you"
        subtitle={`Enter the code sent to ${viewModel.maskedEmail}.`}
        onBack={viewModel.goBack}
        busy={viewModel.isBusy}
      />
      <VerificationForm
        length={viewModel.otpCodeLength}
        code={viewModel.code}
        onChangeCode={viewModel.setCode}
        onVerify={() => { void viewModel.verify(); }}
        verifyLabel="Verify sign-in"
        busy={viewModel.isBusy}
        verifying={viewModel.verifying}
        canVerify={viewModel.canVerify}
        codeVerified={viewModel.codeVerified}
        feedback={viewModel.feedback}
        notice={viewModel.noticeMessage}
      >
        {viewModel.codeVerified ? null : viewModel.restartRequired ? (
          <VerificationActions primaryLabel="Sign in again" onPrimary={viewModel.goBack} disabled={viewModel.isBusy} />
        ) : (
          <VerificationActions
            primaryLabel={viewModel.resending ? 'Requesting code…' : 'Resend code'}
            primaryBusy={viewModel.resending}
            onPrimary={() => { void viewModel.resend(); }}
            secondaryLabel="Use another email"
            onSecondary={viewModel.goBack}
            disabled={viewModel.isBusy}
          />
        )}
      </VerificationForm>
      <Text style={styles.securityCopy}>Use the latest code and never share it with anyone.</Text>
    </AuthScreenLayout>
  );
}
