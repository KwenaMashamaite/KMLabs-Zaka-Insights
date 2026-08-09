import { Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthenticatedScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useRegisterViewModel } from '../../viewmodels/useRegisterViewModel';

export function RegisterView({ colors, styles, themeMode, onAuthenticated }: AuthenticatedScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useRegisterViewModel({ navigation, onAuthenticated });
  return (
    <AuthScreenLayout colors={colors} headerRight={<Text style={styles.stepCount}>1 OF 2</Text>} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <Text style={styles.title}>Create your account.</Text>
      <Text style={styles.subtitle}>Your financial workspace stays private to you.</Text>
      <View style={styles.form}>
        <View style={styles.fieldRow}>
          <AuthField colors={colors} containerStyle={styles.fieldColumn} label="Name" onChangeText={viewModel.setName} placeholder="Name" styles={styles} value={viewModel.name} />
          <AuthField colors={colors} containerStyle={styles.fieldColumn} label="Surname" onChangeText={viewModel.setSurname} placeholder="Surname" styles={styles} value={viewModel.surname} />
        </View>
        <AuthField autoCapitalize="none" colors={colors} keyboardType="email-address" label="Email" onChangeText={viewModel.setEmail} placeholder="you@example.com" styles={styles} value={viewModel.email} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="Password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="At least 8 characters" secureTextEntry styles={styles} value={viewModel.password} />
        <AuthField colors={colors} isVisible={viewModel.isConfirmPasswordVisible} label="Confirm password" onChangeText={viewModel.setConfirmPassword} onToggleVisibility={viewModel.toggleConfirmPasswordVisibility} placeholder="Repeat your password" secureTextEntry styles={styles} value={viewModel.confirmPassword} />
        <Text style={styles.codeHint}>Use 8+ characters with a mix of letters and numbers.</Text>
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Creating account...' : 'Create account'} onPress={() => { void viewModel.submit(); }} styles={styles} />
        <Text style={styles.termsText}>By creating an account, you agree to our Terms and Privacy Policy.</Text>
      </View>
      <Text style={[styles.footerText, { marginTop: 24 }]}>Already have an account? <Text onPress={viewModel.goToLogin} style={styles.footerLink}>Sign in</Text></Text>
    </AuthScreenLayout>
  );
}
