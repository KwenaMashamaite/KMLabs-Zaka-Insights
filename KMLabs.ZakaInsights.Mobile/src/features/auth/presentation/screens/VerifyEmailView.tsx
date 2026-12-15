import { Text } from 'react-native';
import { RouteProp, useNavigation, useRoute } from '@react-navigation/native';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { VerificationActions } from '../components/VerificationActions';
import { VerificationForm } from '../components/VerificationForm';
import { VerificationHeader } from '../components/VerificationHeader';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useVerifyEmailViewModel } from '../../viewmodels/useVerifyEmailViewModel';

export function VerifyEmailView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'VerifyEmail'>>();
  const viewModel = useVerifyEmailViewModel({ email: route.params.email, navigation, onAuthenticated });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} showHeader={false}>
      <VerificationHeader
        colors={colors}
        styles={styles}
        title="Verify your email"
        subtitle={`Enter the code sent to ${viewModel.maskedEmail}.`}
        onBack={viewModel.goBack}
        busy={viewModel.isBusy}
      />
      <VerificationForm
        length={viewModel.codeLength}
        code={viewModel.code}
        onChangeCode={viewModel.setCode}
        onVerify={() => { void viewModel.verify(); }}
        verifyLabel="Verify email"
        busy={viewModel.isBusy}
        verifying={viewModel.verifying}
        canVerify={viewModel.canVerify}
        codeVerified={viewModel.codeVerified}
        feedback={viewModel.feedback}
      >
        <VerificationActions primaryLabel="Check email address" onPrimary={viewModel.goBack} disabled={viewModel.isBusy} />
      </VerificationForm>
      <Text style={styles.securityCopy}>Use the latest code and never share it with anyone.</Text>
    </AuthScreenLayout>
  );
}
