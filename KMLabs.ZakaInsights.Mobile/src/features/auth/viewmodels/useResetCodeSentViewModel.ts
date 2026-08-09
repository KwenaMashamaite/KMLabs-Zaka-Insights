import { useCallback } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';

interface UseResetCodeSentViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
}

export interface ResetCodeSentViewModel extends AuthRequestState {
  email: string;
  openResetPassword: () => void;
  resend: () => Promise<void>;
  goBack: () => void;
  goToLogin: () => void;
}

export function useResetCodeSentViewModel({ email, navigation }: UseResetCodeSentViewModelOptions): ResetCodeSentViewModel {
  const requestState = useAuthRequestState();

  const resend = useCallback(async () => {
    await requestState.runRequest(async (signal) => {
      await authApiClient.requestPasswordReset({ email }, signal);
      requestState.showNotice('A new reset code was sent to your email.');
    });
  }, [email, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    email,
    openResetPassword: () => navigation.replace('ResetPassword', { email }),
    resend,
    goBack: () => navigation.replace('ForgotPassword'),
    goToLogin: () => navigation.replace('Login'),
  };
}
