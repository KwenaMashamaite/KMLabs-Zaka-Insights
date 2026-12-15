import { useCallback, useRef, useState } from 'react';
import { AuthStackParamList } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { completeBiometricSignIn } from '../services/completeBiometricSignIn';

interface UseBiometricStartupViewModelOptions {
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
  onCancelled: () => void;
  onVerificationRequired: (params: AuthStackParamList['VerifySignIn']) => void;
}

export interface BiometricStartupViewModel {
  isBusy: boolean;
  authenticate: () => Promise<void>;
}

export function useBiometricStartupViewModel({
  onAuthenticated,
  onCancelled,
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
        readCredential: () => biometricAuthService.readCredential(),
        clearCredential: () => biometricAuthService.clearCredential(),
        login: (credential) => authApiClient.login(credential, new AbortController().signal),
        rememberAccount: () => biometricAuthService.rememberAccount(),
        setPendingCredential: (credential) => biometricAuthService.setPendingCredential(credential),
        onAuthenticated,
        onVerificationRequired,
        onCancelled,
      });
    } finally {
      setIsBusy(false);
    }
  }, [onAuthenticated, onCancelled, onVerificationRequired]);

  return { isBusy, authenticate };
}
