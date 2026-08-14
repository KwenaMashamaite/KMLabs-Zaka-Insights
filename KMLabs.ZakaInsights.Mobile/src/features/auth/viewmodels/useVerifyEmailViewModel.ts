import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength } from './authValidation';

interface UseVerifyEmailViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface VerifyEmailViewModel extends AuthRequestState {
  email: string;
  code: string;
  setCode: (value: string) => void;
  verify: () => Promise<void>;
  goBack: () => void;
}

export function useVerifyEmailViewModel({ email, navigation, onAuthenticated }: UseVerifyEmailViewModelOptions): VerifyEmailViewModel {
  const [code, setCodeState] = useState('');
  const requestState = useAuthRequestState();

  const setCode = useCallback((value: string) => {
    setCodeState(value.replace(/\D/g, '').slice(0, defaultOtpCodeLength));
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const verify = useCallback(async () => {
    if (code.length !== defaultOtpCodeLength) {
      requestState.showErrorMessage(`Enter the ${defaultOtpCodeLength}-digit code from your email.`);
      return;
    }

    await requestState.runRequest(async (signal) => {
      const token = await authApiClient.verifyEmail({ email, code }, signal);
      await biometricAuthService.rememberAccount();
      await onAuthenticated(token);
    });
  }, [code, email, onAuthenticated, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    email,
    code,
    setCode,
    verify,
    goBack: () => navigation.replace('Register'),
  };
}
