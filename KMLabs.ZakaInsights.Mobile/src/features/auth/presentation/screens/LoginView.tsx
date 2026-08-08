import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';

interface LoginViewProps extends AuthScreenProps {
  googleConfigured: boolean;
  googleReady: boolean;
  onGoogleSignIn: () => void;
}

export function LoginView({ colors, styles, viewModel, themeMode, toggleTheme, googleConfigured, googleReady, onGoogleSignIn }: LoginViewProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <Text style={styles.eyebrow}>Welcome back</Text>
      <Text style={styles.title}>Sign in to your account.</Text>
      <Text style={styles.subtitle}>Use the email address and password associated with your account.</Text>
      <View style={styles.form}>
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email address" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="Password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="Your password" secureTextEntry styles={styles} value={viewModel.password} />
        <View style={styles.inlineActions}>
          <Text />
          <Text accessibilityRole="link" onPress={viewModel.goToForgotPassword} style={styles.mutedLink}>Forgot password?</Text>
        </View>
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Signing in…' : 'Sign in'} onPress={() => { void viewModel.submitLogin(); }} styles={styles} />
        <View style={styles.dividerRow}><View style={styles.divider} /><Text style={styles.dividerText}>OR</Text><View style={styles.divider} /></View>
        <AuthButton colors={colors} disabled={viewModel.isBusy || (googleConfigured && !googleReady)} label="Continue with Google" onPress={onGoogleSignIn} styles={styles} variant="secondary" />
      </View>
      <Text style={[styles.footerText, { marginTop: 26 }]}>New to Zaka Insights? <Text onPress={viewModel.goToRegister} style={styles.footerLink}>Create an account</Text></Text>
    </AuthScreenLayout>
  );
}
