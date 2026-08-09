import { Text, View } from 'react-native';
import { useNavigation, useRoute, RouteProp } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthField } from '../components/AuthField';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { OtpInput } from '../components/OtpInput';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation, AuthStackParamList } from '../../models/AuthNavigation';
import { useResetPasswordViewModel } from '../../viewmodels/useResetPasswordViewModel';

export function ResetPasswordView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const route = useRoute<RouteProp<AuthStackParamList, 'ResetPassword'>>();
  const viewModel = useResetPasswordViewModel({ email: route.params.email, navigation });

  return (
    <AuthScreenLayout colors={colors} headerRight={<Text style={styles.stepCount}>2 OF 2</Text>} styles={styles} themeMode={themeMode} onBack={viewModel.goBack}>
      <View style={styles.iconTile}><Text style={styles.iconTileText}>*</Text></View>
      <Text style={styles.title}>Choose a new{`\n`}password.</Text>
      <Text style={styles.subtitle}>Create a new password for {viewModel.email}.</Text>
      <View style={styles.form}>
        <Text style={styles.fieldLabel}>Reset code</Text>
        <OtpInput colors={colors} length={6} onChangeText={viewModel.setCode} styles={styles} value={viewModel.code} />
        <AuthField colors={colors} isVisible={viewModel.isPasswordVisible} label="New password" onChangeText={viewModel.setPassword} onToggleVisibility={viewModel.togglePasswordVisibility} placeholder="At least 8 characters" secureTextEntry styles={styles} value={viewModel.password} />
        <AuthField colors={colors} isVisible={viewModel.isConfirmPasswordVisible} label="Confirm password" onChangeText={viewModel.setConfirmPassword} onToggleVisibility={viewModel.toggleConfirmPasswordVisibility} placeholder="Repeat your password" secureTextEntry styles={styles} value={viewModel.confirmPassword} />
        <Text style={styles.codeHint}>Use 8+ characters with a mix of letters and numbers.</Text>
        <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
        <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
        <AuthButton colors={colors} disabled={viewModel.isBusy} label={viewModel.isBusy ? 'Updating...' : 'Update password'} onPress={() => { void viewModel.submit(); }} styles={styles} />
      </View>
      <View style={styles.securityCard}>
        <Text style={styles.securityTitle}>Your security matters</Text>
        <Text style={styles.securityCopy}>Choose a password you do not use anywhere else.</Text>
      </View>
    </AuthScreenLayout>
  );
}
