import { Text, View } from 'react-native';
import { RouteProp, useNavigation, useRoute } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useVerifySignInViewModel } from '../../viewmodels/useVerifySignInViewModel';

export function VerifySignInView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'VerifySignIn'>>();
  const viewModel = useVerifySignInViewModel({ ...route.params, navigation, onAuthenticated });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <View style={styles.iconTile}><Text style={styles.iconTileText}>@</Text></View>
      <Text style={styles.title}>Confirm it's you.</Text>
      <Text style={styles.subtitle}>Enter the code we sent to {viewModel.maskedEmail}.</Text>
      <Text style={styles.timer}>{viewModel.otpExpiresAt ? 'CODE EXPIRES SOON' : 'CHECK YOUR INBOX'}</Text>
      <View style={styles.form}>
        <OtpInput colors={colors} length={viewModel.otpCodeLength} onChangeText={viewModel.setCode} styles={styles} value={viewModel.code} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Verifying...' : 'Verify sign in'} onPress={() => { void viewModel.verify(); }} styles={styles} />
        <Text style={[styles.mutedLink, styles.centeredText]}>Didn't receive a code? <Text onPress={() => { void viewModel.resend(); }} style={styles.link}>Resend code</Text></Text>
      </View>
      <Text style={[styles.codeHint, { marginTop: 24 }]}>Having trouble? Go back and check that your email address is correct.</Text>
    </AuthScreenLayout>
  );
}
