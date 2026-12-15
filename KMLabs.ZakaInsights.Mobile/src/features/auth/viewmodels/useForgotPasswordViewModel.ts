import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { requestPasswordResetCode } from '../services/passwordRecovery';
import { isValidEmail, normalizeEmail } from './authValidation';
import { usePasswordRecoveryRequests } from './usePasswordRecoveryRequests';

export function useForgotPasswordViewModel(navigation: AuthStackNavigation) {
  const [email, setEmailState] = useState('');
  const [emailError, setEmailError] = useState<string>();
  const requests = usePasswordRecoveryRequests();

  const setEmail = useCallback((value: string) => {
    setEmailState(value);
    setEmailError(undefined);
    requests.clearFeedback();
  }, [requests.clearFeedback]);

  const submit = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);
    if (!isValidEmail(normalizedEmail)) {
      setEmailError('Enter a valid email address.');
      return;
    }

    await requests.run('request-code', async (signal) => {
      await requestPasswordResetCode(
        normalizedEmail, signal,
        (body, requestSignal) => authApiClient.requestPasswordReset(body, requestSignal),
        (params) => navigation.replace('ResetCodeSent', params),
      );
    });
  }, [email, navigation, requests.run]);

  return {
    ...requests,
    email,
    emailError,
    setEmail,
    submit,
    goBack: () => navigation.replace('Login'),
  };
}
