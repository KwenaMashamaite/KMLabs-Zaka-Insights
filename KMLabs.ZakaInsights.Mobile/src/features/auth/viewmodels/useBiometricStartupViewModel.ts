import { useCallback, useRef } from 'react';
import { AppState } from 'react-native';
import { biometricAuthService } from '../services/BiometricAuthService';
import { toAppError } from '../../../shared/errors/errors';
import { BIOMETRIC_OPERATION_TIMEOUT_MS, withAuthDeadline } from '../services/authLifecycle';
import { completeBiometricSignIn } from '../services/completeBiometricSignIn';

interface UseBiometricStartupViewModelOptions {
  onCancelled: () => void;
  onRestoreSession: (email: string | null) => Promise<boolean>;
  onFailure: (error: unknown) => void;
}

export function useBiometricStartupViewModel({
  onCancelled, onRestoreSession, onFailure,
}: UseBiometricStartupViewModelOptions) {
  const hasStarted = useRef(false);

  const authenticate = useCallback(async () => {
    if (hasStarted.current || AppState.currentState !== 'active') return;
    hasStarted.current = true;
    await completeBiometricSignIn({
      readEnrolledEmail: () => withAuthDeadline(biometricAuthService.readEnrolledEmail(), BIOMETRIC_OPERATION_TIMEOUT_MS),
      restoreSession: onRestoreSession,
      onFailure: (reason) => {
        const error = toAppError(reason);
        if (error.kind === 'sessionExpired' || error.kind === 'validation' || error.kind === 'cancelled') onCancelled();
        else onFailure(error);
      },
      onCancelled,
    });
  }, [onCancelled, onFailure, onRestoreSession]);

  return { authenticate };
}
