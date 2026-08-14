import { useCallback, useRef, useState } from 'react';
import { AuthStackParamList } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { BiometricAuthenticationCancelledError, biometricAuthService } from '../services/BiometricAuthService';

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
      const credential = await biometricAuthService.readCredential();

      if (!credential) {
        await biometricAuthService.clearCredential();
        onCancelled();
        return;
      }

      const result = await authApiClient.login(credential, new AbortController().signal);

      if (result.requiresOtp) {
        if (!result.otpChallengeId) {
          throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
        }

        biometricAuthService.setPendingCredential(credential);
        onVerificationRequired({
          email: credential.email,
          maskedEmail: result.maskedEmail || credential.email,
          otpChallengeId: result.otpChallengeId,
          otpCodeLength: result.otpCodeLength || 6,
          otpExpiresAt: result.otpExpiresAt ?? null,
        });
        return;
      }

      if (!result.token) {
        throw new AuthApiError('Sign-in did not return a valid session.', 200);
      }

      await biometricAuthService.rememberAccount();
      await onAuthenticated(result.token);
    } catch (error) {
      if (error instanceof BiometricAuthenticationCancelledError) {
        onCancelled();
        return;
      }

      onCancelled();
    } finally {
      setIsBusy(false);
    }
  }, [onAuthenticated, onCancelled, onVerificationRequired]);

  return { isBusy, authenticate };
}
