import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { isValidEmail, normalizeEmail } from './authValidation';

export interface ForgotPasswordViewModel extends AuthRequestState {
  email: string;
  setEmail: (value: string) => void;
  submit: () => Promise<void>;
  goBack: () => void;
}

export function useForgotPasswordViewModel(navigation: AuthStackNavigation): ForgotPasswordViewModel {
  const [email, setEmailState] = useState('');
  const requestState = useAuthRequestState();

  const setEmail = useCallback((value: string) => {
    setEmailState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const submit = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!isValidEmail(normalizedEmail)) {
      requestState.showErrorMessage('Enter the email address for your account.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      await authApiClient.requestPasswordReset({ email: normalizedEmail }, signal);
      navigation.replace('ResetCodeSent', { email: normalizedEmail });
    });
  }, [email, navigation, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    email,
    setEmail,
    submit,
    goBack: () => navigation.replace('Login'),
  };
}
