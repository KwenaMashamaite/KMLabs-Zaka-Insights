import { useCallback, useEffect, useRef, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthSessionActivator } from '../models/AuthApiTypes';
import { BiometricAvailability } from '../models/BiometricAvailability';
import { BiometricCredential } from '../models/BiometricCredential';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { completeAuthenticatedSignIn, resolveBiometricPreference } from '../services/loginBiometricPreference';
import { completeBiometricSignIn } from '../services/completeBiometricSignIn';
import { BIOMETRIC_OPERATION_TIMEOUT_MS, SECURE_OPERATION_TIMEOUT_MS, SESSION_VALIDATION_TIMEOUT_MS, withAuthDeadline, withAuthNetworkDeadline } from '../services/authLifecycle';
import { resolveLoginResult } from '../services/resolveLoginResult';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength, isValidEmail, normalizeEmail } from './authValidation';
import { notifyBiometricPreferenceError } from './notifyBiometricPreferenceError';

interface UseLoginViewModelOptions {
  navigation: AuthStackNavigation;
  onAuthenticated: AuthSessionActivator;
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
  reportGoogleFailure: () => void;
  biometricLabel: string;
  isBiometricAvailable: boolean;
  hasSavedBiometricSignIn: boolean;
  signInWithBiometrics: () => Promise<void>;
  isBiometricReady: boolean;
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
  const [availability, setAvailability] = useState<BiometricAvailability>({
    isAvailable: false, kind: 'biometric', label: 'biometrics',
  });
  const [wasBiometricEnabled, setWasBiometricEnabled] = useState(false);
  const [isBiometricReady, setIsBiometricReady] = useState(false);
  const [useBiometricSignIn, setUseBiometricSignIn] = useState(false);
  const requestActive = useRef(false);
  const requestState = useAuthRequestState();

  useEffect(() => {
    let isMounted = true;

    void Promise.all([
      biometricAuthService.getAvailability(),
      biometricAuthService.isEnabled(),
    ]).then(([nextAvailability, enabled]) => {
      if (!isMounted) {
        return;
      }

      setAvailability(nextAvailability);
      setWasBiometricEnabled(enabled);
      setUseBiometricSignIn(enabled);
      setIsBiometricReady(true);
    });

    return () => { isMounted = false; };
  }, []);

  const setEmail = useCallback((value: string) => {
    setEmailState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setPassword = useCallback((value: string) => {
    setPasswordState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const completeSignIn = useCallback(async (
    result: AuthSignInResponse,
    fallbackEmail: string,
    credential: BiometricCredential | null,
  ) => {
    const preference = credential && !availability.isAvailable
      ? { kind: 'unchanged' } as const
      : resolveBiometricPreference(useBiometricSignIn, wasBiometricEnabled, credential);

    const outcome = resolveLoginResult(result, fallbackEmail, defaultOtpCodeLength);
    if (outcome.kind === 'invalid-challenge') {
      throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
    }

    if (outcome.kind === 'verification') {
      biometricAuthService.setPendingPreference(preference);
      navigation.replace('VerifySignIn', outcome.params);
      return;
    }

    if (outcome.kind === 'invalid-session') {
      throw new AuthApiError('Sign-in did not return a valid session.', 200);
    }

    biometricAuthService.clearPendingCredential();
    await completeAuthenticatedSignIn(outcome.token, {
      rememberAccount: () => biometricAuthService.rememberAccount(),
      authenticate: onAuthenticated,
      applyPreference: () => biometricAuthService.applyPreference(preference),
      onPreferenceError: notifyBiometricPreferenceError,
    });
  }, [availability.isAvailable, navigation, onAuthenticated, useBiometricSignIn, wasBiometricEnabled]);

  const runSignIn = useCallback(async (request: (signal: AbortSignal) => Promise<void>) => {
    if (requestActive.current || !isBiometricReady) {
      return;
    }

    requestActive.current = true;
    try {
      await requestState.runRequest(request);
    } finally {
      requestActive.current = false;
    }
  }, [isBiometricReady, requestState.runRequest]);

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

    await runSignIn(async (signal) => {
      let result: AuthSignInResponse;
      try {
        result = await authApiClient.login({ email: normalizedEmail, password }, signal);
      } catch (error) {
        if (error instanceof AuthApiError && error.statusCode === 401) {
          throw new AuthApiError('Sign-in details do not match. Check your email and password.', 401);
        }

        throw error;
      }

      await completeSignIn(result, normalizedEmail, { email: normalizedEmail, password });
    });
  }, [completeSignIn, email, password, requestState.showErrorMessage, runSignIn]);

  const signInWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      requestState.showErrorMessage('Google did not return an identity token. Please try again.');
      return;
    }

    await runSignIn(async (signal) => {
      const result = await authApiClient.googleLogin({ idToken }, signal);
      await completeSignIn(result, result.maskedEmail || 'your verified Google account', null);
    });
  }, [completeSignIn, requestState.showErrorMessage, runSignIn]);

  const signInWithBiometrics = useCallback(async () => {
    if (!availability.isAvailable || !wasBiometricEnabled || !useBiometricSignIn) return;

    await runSignIn(async (signal) => {
      await completeBiometricSignIn({
        readCredential: () => withAuthDeadline(biometricAuthService.readCredential(), BIOMETRIC_OPERATION_TIMEOUT_MS),
        clearCredential: () => withAuthDeadline(biometricAuthService.clearCredential(), SECURE_OPERATION_TIMEOUT_MS),
        login: (credential) => withAuthNetworkDeadline((attempt) => authApiClient.login(credential, attempt),
          SESSION_VALIDATION_TIMEOUT_MS, signal),
        rememberAccount: () => withAuthDeadline(biometricAuthService.rememberAccount(), SECURE_OPERATION_TIMEOUT_MS),
        setPendingCredential: (credential) => { if (!signal.aborted) biometricAuthService.setPendingCredential(credential); },
        onAuthenticated: async (token) => { if (!signal.aborted) await onAuthenticated(token); },
        onVerificationRequired: (params) => { if (!signal.aborted) navigation.replace('VerifySignIn', params); },
        onCancelled: () => undefined,
        onFailure: (reason) => { if (!signal.aborted) throw reason; },
      });
    });
  }, [availability.isAvailable, navigation, onAuthenticated, runSignIn, useBiometricSignIn, wasBiometricEnabled]);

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
    continueWithGoogle: () => requestState.showErrorMessage(
      'Google sign-in is unavailable right now. You can still sign in with your password.',
    ),
    reportGoogleFailure: () => requestState.showErrorMessage(
      'Google sign-in could not be completed. Try again or sign in with your password.',
    ),
    biometricLabel: availability.label,
    isBiometricAvailable: availability.isAvailable,
    hasSavedBiometricSignIn: availability.isAvailable && wasBiometricEnabled && useBiometricSignIn,
    signInWithBiometrics,
    isBiometricReady,
    useBiometricSignIn,
    setUseBiometricSignIn,
    goBack: () => navigation.replace('Welcome'),
    goToRegister: () => navigation.replace('Register'),
    goToForgotPassword: () => navigation.replace('ForgotPassword'),
  };
}