import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { normalizeVerificationCode, VerificationFeedback, VerificationSession } from '../services/verificationCode';
import { AuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength, maskEmail } from './authValidation';
import { useVerificationRequestState } from './useVerificationRequestState';

interface UseVerifyEmailViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface VerifyEmailViewModel extends AuthRequestState {
  maskedEmail: string;
  code: string;
  codeLength: number;
  codeVerified: boolean;
  verifying: boolean;
  canVerify: boolean;
  feedback?: VerificationFeedback;
  setCode: (value: string) => void;
  verify: () => Promise<void>;
  goBack: () => void;
}

export function useVerifyEmailViewModel({ email, navigation, onAuthenticated }: UseVerifyEmailViewModelOptions): VerifyEmailViewModel {
  const [code, setCodeState] = useState('');
  const [codeVerified, setCodeVerified] = useState(false);
  const [session] = useState(() => new VerificationSession());
  const requests = useVerificationRequestState();

  const setCode = useCallback((value: string) => {
    setCodeState(normalizeVerificationCode(value, defaultOtpCodeLength));
    requests.clearFeedback();
  }, [requests.clearFeedback]);

  const verify = useCallback(async () => {
    if (!codeVerified && code.length !== defaultOtpCodeLength) {
      requests.showFeedback({
        title: 'Enter the verification code',
        message: `Enter the ${defaultOtpCodeLength}-digit code from your email.`,
      });
      return;
    }

    await requests.run('verify-email', async (signal) => {
      await session.complete(
        () => authApiClient.verifyEmail({ email, code }, signal),
        () => setCodeVerified(true),
        async (token) => {
          await biometricAuthService.rememberAccount();
          if (!signal.aborted) await onAuthenticated(token);
        },
        signal,
      );
    });
  }, [code, codeVerified, email, onAuthenticated, requests.run, requests.showFeedback, session]);

  return {
    ...requests,
    maskedEmail: maskEmail(email),
    code,
    codeLength: defaultOtpCodeLength,
    codeVerified,
    verifying: requests.activeOperation === 'verify-email',
    canVerify: codeVerified || code.length === defaultOtpCodeLength,
    setCode,
    verify,
    goBack: () => navigation.replace('Register'),
  };
}
