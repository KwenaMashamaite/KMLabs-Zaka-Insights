import { useCallback, useEffect, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { BiometricAvailability } from '../models/BiometricAvailability';
import { BiometricCredential } from '../models/BiometricCredential';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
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
  biometricLabel: string;
  isBiometricAvailable: boolean;
  useBiometricSignIn: boolean;
  setUseBiometricSignIn: (value: boolean) => void;
  goBack: () => void;
  goToRegister: () => void;
  goToForgotPassword: () => void;
}

export function useLoginViewModel({ navigation, onAuthenticated }: UseLoginViewModelOptions): LoginViewModel {
  const [email, setEmailState] = useState('');
  const [password, setPasswordState] = useState('');
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [biometricAvailability, setBiometricAvailability] = useState<BiometricAvailability>({ isAvailable: false, kind: 'biometric', label: 'biometrics' });
  const [isBiometricEnabled, setIsBiometricEnabled] = useState(false);
  const [useBiometricSignIn, setUseBiometricSignIn] = useState(false);
  const requestState = useAuthRequestState();

  useEffect(() => {
    let isMounted = true;

    void Promise.all([biometricAuthService.getAvailability(), biometricAuthService.isEnabled()]).then(([availability, enabled]) => {
      if (!isMounted) {
        return;
      }

      setBiometricAvailability(availability);
      setIsBiometricEnabled(enabled);
      setUseBiometricSignIn(enabled);
    });

    return () => {
      isMounted = false;
    };
  }, []);

  const setEmail = useCallback((value: string) => {
    setEmailState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setPassword = useCallback((value: string) => {
    setPasswordState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setBiometricSignIn = useCallback((value: boolean) => {
    setUseBiometricSignIn(value);

    if (!value && isBiometricEnabled) {
      setIsBiometricEnabled(false);
      void biometricAuthService.clearCredential().catch(() => {
        setIsBiometricEnabled(true);
        setUseBiometricSignIn(true);
        requestState.showNotice('Biometric sign-in could not be disabled on this phone.');
      });
    }
  }, [isBiometricEnabled, requestState.showNotice]);

  const completeSignIn = useCallback(async (result: AuthSignInResponse, fallbackEmail: string, biometricCredential?: BiometricCredential) => {
    if (result.requiresOtp) {
      if (!result.otpChallengeId) {
        throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
      }

      if (biometricCredential && useBiometricSignIn) {
        biometricAuthService.setPendingCredential(biometricCredential);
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

    if (biometricCredential && useBiometricSignIn) {
      try {
        await biometricAuthService.saveCredential(biometricCredential);
        setIsBiometricEnabled(true);
      } catch {
        requestState.showNotice('You are signed in, but biometric sign-in could not be enabled on this phone.');
      }
    }

    await biometricAuthService.rememberAccount();
    await onAuthenticated(result.token);
  }, [navigation, onAuthenticated, requestState.showNotice, useBiometricSignIn]);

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
      await completeSignIn(result, normalizedEmail, { email: normalizedEmail, password });
    });
  }, [completeSignIn, email, password, requestState, requestState.runRequest]);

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
    biometricLabel: biometricAvailability.label,
    isBiometricAvailable: biometricAvailability.isAvailable,
    useBiometricSignIn,
    setUseBiometricSignIn: setBiometricSignIn,
    goBack: () => navigation.replace('Welcome'),
    goToRegister: () => navigation.replace('Register'),
    goToForgotPassword: () => navigation.replace('ForgotPassword'),
  };
}
