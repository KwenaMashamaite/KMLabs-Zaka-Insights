import { useCallback } from 'react';
import { Linking } from 'react-native';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { maskEmail } from './authValidation';
import { usePasswordRecoveryRequests } from './usePasswordRecoveryRequests';

interface UseResetCodeSentViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
}

export function useResetCodeSentViewModel({ email, navigation }: UseResetCodeSentViewModelOptions) {
  const requests = usePasswordRecoveryRequests();

  const resend = useCallback(async () => {
    await requests.run('request-code', async (signal) => {
      await authApiClient.requestPasswordReset({ email }, signal);
      requests.setNotice('If an account matches, a new code will be sent.');
    });
  }, [email, requests.run, requests.setNotice]);

  const openEmail = useCallback(async () => {
    await requests.run('open-email', async () => {
      await Linking.openURL('mailto:');
    });
  }, [requests.run]);

  return {
    ...requests,
    maskedEmail: maskEmail(email),
    openResetPassword: () => navigation.replace('ResetPassword', { email }),
    resend,
    openEmail,
    changeEmail: () => navigation.replace('ForgotPassword'),
    goToLogin: () => navigation.replace('Login'),
  };
}
