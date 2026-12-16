import { useEffect } from 'react';
import { AppState } from 'react-native';
import { AuthScreenProps } from './AuthScreenProps';
import { StartupLayout } from '../components/StartupLayout';
import { StartupProgress } from '../components/StartupProgress';
import { useBiometricStartupViewModel } from '../../viewmodels/useBiometricStartupViewModel';

interface BiometricStartupViewProps extends AuthScreenProps {
  onCancelled: () => void;
  onRestoreSession: (email: string | null) => Promise<boolean>;
  onFailure: (error: unknown) => void;
}

export function BiometricStartupView({
  colors,
  themeMode,
  onCancelled,
  onRestoreSession,
  onFailure,
}: BiometricStartupViewProps) {
  const viewModel = useBiometricStartupViewModel({ onCancelled, onRestoreSession, onFailure });

  useEffect(() => {
    const subscription = AppState.addEventListener('change', (next) => {
      if (next === 'active') void viewModel.authenticate();
    });
    void viewModel.authenticate();
    return () => subscription.remove();
  }, [viewModel.authenticate]);

  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <StartupProgress colors={colors} />
    </StartupLayout>
  );
}
