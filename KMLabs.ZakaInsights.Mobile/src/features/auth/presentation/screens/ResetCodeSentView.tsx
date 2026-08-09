import { Text, View } from 'react-native';
import { useNavigation, useRoute, RouteProp } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useResetCodeSentViewModel } from '../../viewmodels/useResetCodeSentViewModel';

export function ResetCodeSentView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'ResetCodeSent'>>();
  const viewModel = useResetCodeSentViewModel({ email: route.params.email, navigation });

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <View style={styles.centeredBody}>
        <View style={styles.successMark}><Text style={styles.successMarkText}>✓</Text></View>
        <Text style={[styles.title, styles.centeredText]}>Check your inbox.</Text>
        <Text style={[styles.subtitle, styles.centeredText]}>We sent a password reset code to {viewModel.email}.</Text>
        <View style={[styles.form, { width: '100%' }]}>
          <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
          <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
          <AuthButton colors={colors} disabled={viewModel.isBusy} label="Open email app" onPress={viewModel.openResetPassword} styles={styles} />
          <AuthButton colors={colors} disabled={viewModel.isBusy} label="Resend code" onPress={() => { void viewModel.resend(); }} styles={styles} variant="secondary" />
        </View>
        <View style={[styles.securityCard, { width: '100%' }]}>
          <Text style={styles.securityTitle}>Keep your account secure</Text>
          <Text style={styles.securityCopy}>Only use the latest code sent to your inbox. Never share it with anyone.</Text>
        </View>
        <Text onPress={viewModel.goToLogin} style={[styles.mutedLink, { marginTop: 22 }]}>Back to sign in</Text>
      </View>
    </AuthScreenLayout>
  );
}
