import { useEffect } from 'react';
import { AuthScreenProps } from './AuthScreenProps';
import { StartupLayout } from '../components/StartupLayout';
import { StartupProgress } from '../components/StartupProgress';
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
    <StartupLayout colors={colors} themeMode={themeMode}>
      <StartupProgress colors={colors} />
    </StartupLayout>
  );
}
