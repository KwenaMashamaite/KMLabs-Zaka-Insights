import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthMessage } from '../components/AuthMessage';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';

export function ResetCodeSentView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onBack={viewModel.goBack} onToggleTheme={toggleTheme}>
      <View style={styles.resetCard}>
        <View style={styles.resetIcon}><Text style={styles.resetIconText}>@</Text></View>
        <Text style={[styles.title, styles.centeredText]}>Check your inbox.</Text>
        <Text style={[styles.subtitle, styles.centeredText]}>A password reset code was sent to {viewModel.email || 'your email address'}.</Text>
        <View style={[styles.form, { width: '100%' }]}>
          <AuthMessage message={viewModel.errorMessage} styles={styles} type="error" />
          <AuthMessage message={viewModel.noticeMessage} styles={styles} type="notice" />
          <AuthButton colors={colors} disabled={viewModel.isBusy} label="Enter reset code" onPress={viewModel.openResetPassword} styles={styles} />
          <AuthButton colors={colors} disabled={viewModel.isBusy} label="Resend code" onPress={() => { void viewModel.resendResetCode(); }} styles={styles} variant="secondary" />
        </View>
      </View>
    </AuthScreenLayout>
  );
}
