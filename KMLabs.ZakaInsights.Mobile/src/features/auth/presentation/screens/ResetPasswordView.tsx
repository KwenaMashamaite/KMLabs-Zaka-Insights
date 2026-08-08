import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthScreenProps } from './AuthScreenProps';

export function ResetPasswordView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Choose a new password</Text>
      <Text style={styles.title}>Secure your account.</Text>
      <Text style={styles.subtitle}>Use the code from your email, then choose a new password for {viewModel.email || 'your account'}.</Text>
      <View style={styles.form}>
        <OtpInput colors={colors} length={6} onChangeText={viewModel.setResetCode} styles={styles} value={viewModel.resetCode} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="New password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="At least 8 characters" secureTextEntry styles={styles} value={viewModel.password} />
        <AuthField colors={colors} isVisible={viewModel.isConfirmPasswordVisible} label="Confirm password" onChangeText={viewModel.setConfirmPassword} onToggleVisibility={viewModel.toggleConfirmPasswordVisibility} placeholder="Repeat your password" secureTextEntry styles={styles} value={viewModel.confirmPassword} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Updating…' : 'Update password'} onPress={() => { void viewModel.updatePassword(); }} styles={styles} />
      </View>
    </AuthScreenLayout>
  );
}
