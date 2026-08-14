import { useEffect } from 'react';
import { StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AuthScreenProps } from './AuthScreenProps';
import { LogoMark } from '../components/LogoMark';
import { useBiometricStartupViewModel } from '../../viewmodels/useBiometricStartupViewModel';
import { AuthStackParamList } from '../../models/AuthNavigation';
import { AuthTokenResponse } from '../../models/AuthApiTypes';

interface BiometricStartupViewProps extends AuthScreenProps {
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
  onCancelled: () => void;
  onVerificationRequired: (params: AuthStackParamList['VerifySignIn']) => void;
}

export function BiometricStartupView({
  colors,
  styles,
  themeMode,
  onAuthenticated,
  onCancelled,
  onVerificationRequired,
}: BiometricStartupViewProps) {
  const viewModel = useBiometricStartupViewModel({ onAuthenticated, onCancelled, onVerificationRequired });

  useEffect(() => {
    void viewModel.authenticate();
  }, [viewModel.authenticate]);

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.splash}>
        <LogoMark colors={colors} styles={styles} large />
        <Text style={styles.splashTitle}>ZakaInsights</Text>
        <Text style={styles.splashCaption}>{viewModel.isBusy ? 'Confirm your identity to continue.' : 'Returning you to your account.'}</Text>
        <Text style={styles.splashTrust}>PRIVATE · SECURE · YOURS</Text>
      </View>
    </SafeAreaView>
  );
}
