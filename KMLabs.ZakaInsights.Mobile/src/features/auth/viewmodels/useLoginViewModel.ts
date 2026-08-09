import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength, isValidEmail, normalizeEmail } from './authValidation';

interface UseLoginViewModelOptions {
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface LoginViewModel extends AuthRequestState {
  email: string;
  password: string;
  isPasswordVisible: boolean;
  setEmail: (value: string) => void;
  setPassword: (value: string) => void;
  togglePasswordVisibility: () => void;
  submit: () => Promise<void>;
  signInWithGoogle: (idToken: string) => Promise<void>;
  continueWithGoogle: () => void;
  goBack: () => void;
  goToRegister: () => void;
  goToForgotPassword: () => void;
}

export function useLoginViewModel({ navigation, onAuthenticated }: UseLoginViewModelOptions): LoginViewModel {
  const [email, setEmailState] = useState('');
  const [password, setPasswordState] = useState('');
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const requestState = useAuthRequestState();

  const setEmail = useCallback((value: string) => {
    setEmailState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setPassword = useCallback((value: string) => {
    setPasswordState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const completeSignIn = useCallback(async (result: AuthSignInResponse, fallbackEmail: string) => {
    if (result.requiresOtp) {
      if (!result.otpChallengeId) {
        throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
      }

      navigation.replace('VerifySignIn', {
        email: fallbackEmail,
        maskedEmail: result.maskedEmail || fallbackEmail,
        otpChallengeId: result.otpChallengeId,
        otpCodeLength: result.otpCodeLength || defaultOtpCodeLength,
        otpExpiresAt: result.otpExpiresAt ?? null,
      });
      return;
    }

    if (!result.token) {
      throw new AuthApiError('Sign-in did not return a valid session.', 200);
    }

    await onAuthenticated(result.token);
  }, [navigation, onAuthenticated]);

  const submit = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!isValidEmail(normalizedEmail)) {
      requestState.showErrorMessage('Enter a valid email address.');
      return;
    }

    if (!password) {
      requestState.showErrorMessage('Enter your password to continue.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      const result = await authApiClient.login({ email: normalizedEmail, password }, signal);
      await completeSignIn(result, normalizedEmail);
    });
  }, [completeSignIn, email, password, requestState, requestState.runRequest, requestState.showNotice]);

  const signInWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      requestState.showNotice('Google did not return an identity token. Please try again.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      const result = await authApiClient.googleLogin({ idToken }, signal);
      await completeSignIn(result, result.maskedEmail || 'your verified Google account');
    });
  }, [completeSignIn, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    email,
    password,
    isPasswordVisible,
    setEmail,
    setPassword,
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    submit,
    signInWithGoogle,
    continueWithGoogle: () => requestState.showNotice('Google sign-in needs a configured Google identity provider before it can be used.'),
    goBack: () => navigation.replace('Welcome'),
    goToRegister: () => navigation.replace('Register'),
    goToForgotPassword: () => navigation.replace('ForgotPassword'),
  };
}
