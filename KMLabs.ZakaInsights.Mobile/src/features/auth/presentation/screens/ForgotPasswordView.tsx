import { Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useForgotPasswordViewModel } from '../../viewmodels/useForgotPasswordViewModel';

export function ForgotPasswordView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useForgotPasswordViewModel(navigation);

  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <View style={styles.iconTile}><Text style={styles.iconTileText}>*</Text></View>
      <Text style={styles.title}>Reset your{`\n`}password.</Text>
      <Text style={styles.subtitle}>Enter the email linked to your account and we'll send you a secure reset code.</Text>
      <View style={styles.form}>
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Sending code...' : 'Send reset code'} onPress={() => { void viewModel.submit(); }} styles={styles} />
      </View>
      <View style={styles.infoCard}>
        <Text style={styles.infoTitle}>What happens next</Text>
        <Text style={styles.infoCopy}>We'll send a one-time code to your inbox. It expires shortly and can only be used once.</Text>
      </View>
    </AuthScreenLayout>
  );
}
