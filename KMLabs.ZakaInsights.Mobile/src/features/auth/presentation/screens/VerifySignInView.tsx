import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthScreenProps } from './AuthScreenProps';

export function VerifySignInView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Extra verification</Text>
      <Text style={styles.title}>Enter your sign-in code.</Text>
      <Text style={styles.subtitle}>We sent a code to {viewModel.maskedEmail}.</Text>
      <View style={styles.form}>
        <OtpInput colors={colors} length={viewModel.otpCodeLength} onChangeText={viewModel.setSignInOtp} styles={styles} value={viewModel.signInOtp} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Verifying…' : 'Continue'} onPress={() => { void viewModel.verifySignIn(); }} styles={styles} />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label="Resend code" onPress={() => { void viewModel.resendSignInOtp(); }} styles={styles} variant="secondary" />
      </View>
    </AuthScreenLayout>
  );
}
