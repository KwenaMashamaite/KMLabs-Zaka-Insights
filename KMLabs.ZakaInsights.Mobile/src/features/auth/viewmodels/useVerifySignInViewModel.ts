import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { completeAuthenticatedSignIn } from '../services/loginBiometricPreference';
import { notifyBiometricPreferenceError } from './notifyBiometricPreferenceError';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength } from './authValidation';

interface UseVerifySignInViewModelOptions {
  email: string;
  maskedEmail: string;
  otpChallengeId: string;
  otpCodeLength: number;
  otpExpiresAt: string | null;
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface VerifySignInViewModel extends AuthRequestState {
  maskedEmail: string;
  code: string;
  otpCodeLength: number;
  otpExpiresAt: string | null;
  setCode: (value: string) => void;
  verify: () => Promise<void>;
  resend: () => Promise<void>;
  goBack: () => void;
}

export function useVerifySignInViewModel({
  email,
  maskedEmail,
  otpChallengeId: initialChallengeId,
  otpCodeLength: initialCodeLength,
  otpExpiresAt: initialExpiresAt,
  navigation,
  onAuthenticated,
}: UseVerifySignInViewModelOptions): VerifySignInViewModel {
  const [code, setCodeState] = useState('');
  const [otpChallengeId, setOtpChallengeId] = useState(initialChallengeId);
  const [otpCodeLength, setOtpCodeLength] = useState(initialCodeLength || defaultOtpCodeLength);
  const [otpExpiresAt, setOtpExpiresAt] = useState(initialExpiresAt);
  const [currentMaskedEmail, setCurrentMaskedEmail] = useState(maskedEmail);
  const requestState = useAuthRequestState();

  const setCode = useCallback((value: string) => {
    setCodeState(value.replace(/\D/g, '').slice(0, otpCodeLength));
    requestState.clearMessages();
  }, [otpCodeLength, requestState.clearMessages]);

  const verify = useCallback(async () => {
    if (!otpChallengeId) {
      requestState.showErrorMessage('This sign-in challenge has expired. Please sign in again.');
      return;
    }

    if (code.length !== otpCodeLength) {
      requestState.showErrorMessage(`Enter the ${otpCodeLength}-digit code from your email.`);
      return;
    }

    await requestState.runRequest(async (signal) => {
      const token = await authApiClient.verifySignInOtp({ otpChallengeId, code }, signal);
      await completeAuthenticatedSignIn(token, {
        rememberAccount: () => biometricAuthService.rememberAccount(),
        authenticate: onAuthenticated,
        applyPreference: () => biometricAuthService.finalizePendingPreference(),
        onPreferenceError: notifyBiometricPreferenceError,
      });
    });
  }, [code, onAuthenticated, otpChallengeId, otpCodeLength, requestState, requestState.runRequest, requestState.showNotice]);

  const resend = useCallback(async () => {
    if (!otpChallengeId) {
      requestState.showErrorMessage('This sign-in challenge has expired. Please sign in again.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      const result = await authApiClient.resendSignInOtp({ otpChallengeId }, signal);
      setOtpChallengeId(result.otpChallengeId ?? otpChallengeId);
      setOtpExpiresAt(result.otpExpiresAt ?? null);
      setOtpCodeLength(result.otpCodeLength || defaultOtpCodeLength);
      setCurrentMaskedEmail(result.maskedEmail || currentMaskedEmail);
      setCodeState('');
      requestState.showNotice('A new verification code was sent.');
    });
  }, [currentMaskedEmail, otpChallengeId, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    maskedEmail: currentMaskedEmail,
    code,
    otpCodeLength,
    otpExpiresAt,
    setCode,
    verify,
    resend,
    goBack: () => {
      biometricAuthService.clearPendingCredential();
      navigation.replace('Login');
    },
  };
}
