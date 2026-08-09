import { Text, View } from 'react-native';
import { useNavigation, useRoute, RouteProp } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useVerifyEmailViewModel } from '../../viewmodels/useVerifyEmailViewModel';

export function VerifyEmailView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'VerifyEmail'>>();
  const viewModel = useVerifyEmailViewModel({ email: route.params.email, navigation, onAuthenticated });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <View style={styles.iconTile}><Text style={styles.iconTileText}>@</Text></View>
      <Text style={styles.title}>Verify your email.</Text>
      <Text style={styles.subtitle}>We sent a 6-digit code to {viewModel.email}.</Text>
      <View style={styles.form}>
        <OtpInput colors={colors} length={6} onChangeText={viewModel.setCode} styles={styles} value={viewModel.code} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Verifying...' : 'Verify email'} onPress={() => { void viewModel.verify(); }} styles={styles} />
        <Text style={[styles.mutedLink, styles.centeredText]}>Didn't receive it? <Text style={styles.link}>Resend code</Text></Text>
      </View>
      <View style={styles.securityCard}>
        <Text style={styles.securityTitle}>Your security matters</Text>
        <Text style={styles.securityCopy}>Never share your verification code. ZakaInsights will never ask for it outside the app.</Text>
      </View>
    </AuthScreenLayout>
  );
}
