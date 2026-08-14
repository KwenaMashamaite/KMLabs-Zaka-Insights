import { useCallback, useEffect, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { BiometricAvailability } from '../models/BiometricAvailability';
import { BiometricCredential } from '../models/BiometricCredential';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { BiometricAuthenticationCancelledError, biometricAuthService } from '../services/BiometricAuthService';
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
  isBiometricEnabled: boolean;
  useBiometricSignIn: boolean;
  setUseBiometricSignIn: (value: boolean) => void;
  signInWithBiometrics: () => Promise<void>;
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
  const [isBiometricFallbackActive, setIsBiometricFallbackActive] = useState(false);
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

    await onAuthenticated(result.token);
  }, [navigation, onAuthenticated, requestState.showNotice, useBiometricSignIn]);

  const signInWithBiometrics = useCallback(async () => {
    if (!biometricAvailability.isAvailable || !isBiometricEnabled) {
      requestState.showNotice('Set up biometric sign-in after signing in with your password.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      let credential: BiometricCredential | null;

      try {
        credential = await biometricAuthService.readCredential();
      } catch (error) {
        if (error instanceof BiometricAuthenticationCancelledError) {
          setIsBiometricFallbackActive(true);
          requestState.clearMessages();
          return;
        }

        throw error;
      }

      if (!credential) {
        setIsBiometricFallbackActive(true);
        setIsBiometricEnabled(false);
        setUseBiometricSignIn(false);
        requestState.showErrorMessage('Biometric sign-in is no longer available. Sign in with your password to set it up again.');
        return;
      }

      const result = await authApiClient.login(credential, signal);
      await completeSignIn(result, credential.email);
    });
  }, [biometricAvailability.isAvailable, completeSignIn, isBiometricEnabled, requestState, requestState.runRequest, requestState.showErrorMessage, requestState.showNotice]);

  const submit = useCallback(async () => {
    if (biometricAvailability.isAvailable && isBiometricEnabled && !isBiometricFallbackActive) {
      await signInWithBiometrics();
      return;
    }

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
  }, [biometricAvailability.isAvailable, completeSignIn, email, isBiometricEnabled, isBiometricFallbackActive, password, requestState, requestState.runRequest, requestState.showNotice, signInWithBiometrics]);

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
    isBiometricEnabled,
    useBiometricSignIn,
    setUseBiometricSignIn,
    signInWithBiometrics,
    goBack: () => navigation.replace('Welcome'),
    goToRegister: () => navigation.replace('Register'),
    goToForgotPassword: () => navigation.replace('ForgotPassword'),
  };
}
