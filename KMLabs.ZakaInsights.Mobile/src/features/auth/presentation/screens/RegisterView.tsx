import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';

interface RegisterViewProps extends AuthScreenProps {
  googleConfigured: boolean;
  googleReady: boolean;
  onGoogleRegister: () => void;
}

export function RegisterView({ colors, styles, viewModel, themeMode, toggleTheme, googleConfigured, googleReady, onGoogleRegister }: RegisterViewProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Get started</Text>
      <Text style={styles.title}>Create your account.</Text>
      <Text style={styles.subtitle}>Your details are used to create and secure your Zaka Insights account.</Text>
      <View style={styles.form}>
        <AuthField colors={colors} label="First name" onChangeText={viewModel.setName} placeholder="Your first name" styles={styles} value={viewModel.name} />
        <AuthField colors={colors} label="Surname" onChangeText={viewModel.setSurname} placeholder="Your surname" styles={styles} value={viewModel.surname} />
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email address" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="Password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="At least 8 characters" secureTextEntry styles={styles} value={viewModel.password} />
        <AuthField colors={colors} isVisible={viewModel.isConfirmPasswordVisible} label="Confirm password" onChangeText={viewModel.setConfirmPassword} onToggleVisibility={viewModel.toggleConfirmPasswordVisibility} placeholder="Repeat your password" secureTextEntry styles={styles} value={viewModel.confirmPassword} />
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Creating account…' : 'Create account'} onPress={() => { void viewModel.submitRegistration(); }} styles={styles} />
        <View style={styles.dividerRow}><View style={styles.divider} /><Text style={styles.dividerText}>OR</Text><View style={styles.divider} /></View>
        <AuthButton colors={colors} disabled={viewModel.isBusy || (googleConfigured && !googleReady)} label="Sign up with Google" onPress={onGoogleRegister} styles={styles} variant="secondary" />
      </View>
      <Text style={[styles.footerText, { marginTop: 26 }]}>Already have an account? <Text onPress={viewModel.goToLogin} style={styles.footerLink}>Sign in</Text></Text>
    </AuthScreenLayout>
  );
}
