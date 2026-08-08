import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthScreenProps } from './AuthScreenProps';

export function VerifyEmailView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Verify your email</Text>
      <Text style={styles.title}>Check your inbox.</Text>
      <Text style={styles.subtitle}>Enter the verification code sent to {viewModel.email || 'your email address'}.</Text>
      <View style={styles.form}>
        <OtpInput colors={colors} length={6} onChangeText={viewModel.setEmailOtp} styles={styles} value={viewModel.emailOtp} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Verifying…' : 'Verify email'} onPress={() => { void viewModel.verifyEmail(); }} styles={styles} />
      </View>
    </AuthScreenLayout>
  );
}
