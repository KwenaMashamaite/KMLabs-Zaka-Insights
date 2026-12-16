import { useCallback, useRef, useState } from 'react';
import { AuthStackParamList } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { toAppError } from '../../../shared/errors/errors';
import { BIOMETRIC_OPERATION_TIMEOUT_MS, SECURE_OPERATION_TIMEOUT_MS, SESSION_VALIDATION_TIMEOUT_MS, withAuthDeadline, withAuthNetworkDeadline } from '../services/authLifecycle';
import { completeBiometricSignIn } from '../services/completeBiometricSignIn';

interface UseBiometricStartupViewModelOptions {
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
  onCancelled: () => void;
  onRestoreSession: (email: string) => Promise<boolean>;
  onFailure: (error: unknown) => void;
  onVerificationRequired: (params: AuthStackParamList['VerifySignIn']) => void;
}

export interface BiometricStartupViewModel {
  isBusy: boolean;
  authenticate: () => Promise<void>;
}

export function useBiometricStartupViewModel({
  onAuthenticated,
  onCancelled,
  onRestoreSession,
  onFailure,
  onVerificationRequired,
}: UseBiometricStartupViewModelOptions): BiometricStartupViewModel {
  const [isBusy, setIsBusy] = useState(false);
  const hasStarted = useRef(false);

  const authenticate = useCallback(async () => {
    if (hasStarted.current) {
      return;
    }

    hasStarted.current = true;
    setIsBusy(true);

    try {
      await completeBiometricSignIn({
        readCredential: () => withAuthDeadline(biometricAuthService.readCredential(), BIOMETRIC_OPERATION_TIMEOUT_MS),
        clearCredential: () => withAuthDeadline(biometricAuthService.clearCredential(), SECURE_OPERATION_TIMEOUT_MS),
        restoreSession: onRestoreSession,
        login: (credential) => withAuthNetworkDeadline((signal) => authApiClient.login(credential, signal), SESSION_VALIDATION_TIMEOUT_MS),
        rememberAccount: () => withAuthDeadline(biometricAuthService.rememberAccount(), SECURE_OPERATION_TIMEOUT_MS),
        onFailure: (reason) => {
          const error = toAppError(reason);
          if (error.kind === 'sessionExpired' || error.kind === 'validation' || error.kind === 'cancelled') onCancelled();
          else onFailure(error);
        },
        setPendingCredential: (credential) => biometricAuthService.setPendingCredential(credential),
        onAuthenticated,
        onVerificationRequired,
        onCancelled,
      });
    } finally {
      setIsBusy(false);
    }
  }, [onAuthenticated, onCancelled, onFailure, onRestoreSession, onVerificationRequired]);

  return { isBusy, authenticate };
}
