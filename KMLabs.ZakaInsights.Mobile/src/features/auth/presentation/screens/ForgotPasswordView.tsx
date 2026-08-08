import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';

export function ForgotPasswordView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Password help</Text>
      <Text style={styles.title}>Reset your password.</Text>
      <Text style={styles.subtitle}>Enter your account email and we will send a reset code.</Text>
      <View style={styles.form}>
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email address" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Sending code…' : 'Send reset code'} onPress={() => { void viewModel.requestPasswordReset(); }} styles={styles} />
      </View>
    </AuthScreenLayout>
  );
}
