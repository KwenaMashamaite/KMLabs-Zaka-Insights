import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength, isValidEmail, isValidPassword, normalizeEmail } from './authValidation';

interface UseRegisterViewModelOptions {
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface RegisterViewModel extends AuthRequestState {
  name: string;
  surname: string;
  email: string;
  password: string;
  confirmPassword: string;
  isPasswordVisible: boolean;
  isConfirmPasswordVisible: boolean;
  setName: (value: string) => void;
  setSurname: (value: string) => void;
  setEmail: (value: string) => void;
  setPassword: (value: string) => void;
  setConfirmPassword: (value: string) => void;
  togglePasswordVisibility: () => void;
  toggleConfirmPasswordVisibility: () => void;
  submit: () => Promise<void>;
  registerWithGoogle: (idToken: string) => Promise<void>;
  continueWithGoogle: () => void;
  goBack: () => void;
  goToLogin: () => void;
}

export function useRegisterViewModel({ navigation, onAuthenticated }: UseRegisterViewModelOptions): RegisterViewModel {
  const [name, setNameState] = useState('');
  const [surname, setSurnameState] = useState('');
  const [email, setEmailState] = useState('');
  const [password, setPasswordState] = useState('');
  const [confirmPassword, setConfirmPasswordState] = useState('');
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [isConfirmPasswordVisible, setIsConfirmPasswordVisible] = useState(false);
  const requestState = useAuthRequestState();

  const setField = useCallback((setter: (value: string) => void, value: string) => {
    setter(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const completeGoogleRegistration = useCallback(async (result: AuthSignInResponse) => {
    if (result.requiresOtp) {
      if (!result.otpChallengeId) {
        throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
      }

      navigation.replace('VerifySignIn', {
        email: result.maskedEmail || 'your verified Google account',
        maskedEmail: result.maskedEmail || 'your verified Google account',
        otpChallengeId: result.otpChallengeId,
        otpCodeLength: result.otpCodeLength || defaultOtpCodeLength,
        otpExpiresAt: result.otpExpiresAt ?? null,
      });
      return;
    }

    if (!result.token) {
      throw new AuthApiError('Google registration did not return a valid session.', 200);
    }

    await biometricAuthService.rememberAccount();
    await onAuthenticated(result.token);
  }, [navigation, onAuthenticated]);

  const submit = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!name.trim() || !surname.trim()) {
      requestState.showErrorMessage('Enter your name and surname.');
      return;
    }

    if (!isValidEmail(normalizedEmail)) {
      requestState.showErrorMessage('Enter a valid email address.');
      return;
    }

    if (!isValidPassword(password)) {
      requestState.showErrorMessage('Use at least 8 characters with letters and numbers.');
      return;
    }

    if (password !== confirmPassword) {
      requestState.showErrorMessage('Your passwords do not match.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      await authApiClient.register(
        { name: name.trim(), surname: surname.trim(), email: normalizedEmail, password },
        signal,
      );
      navigation.replace('VerifyEmail', { email: normalizedEmail });
    });
  }, [confirmPassword, email, name, navigation, password, requestState, requestState.runRequest, requestState.showNotice, surname]);

  const registerWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      requestState.showNotice('Google did not return an identity token. Please try again.');
      return;
    }

    await requestState.runRequest(async (signal) => {
      const result = await authApiClient.googleRegister({ idToken }, signal);
      await completeGoogleRegistration(result);
    });
  }, [completeGoogleRegistration, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    name,
    surname,
    email,
    password,
    confirmPassword,
    isPasswordVisible,
    isConfirmPasswordVisible,
    setName: (value) => setField(setNameState, value),
    setSurname: (value) => setField(setSurnameState, value),
    setEmail: (value) => setField(setEmailState, value),
    setPassword: (value) => setField(setPasswordState, value),
    setConfirmPassword: (value) => setField(setConfirmPasswordState, value),
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    toggleConfirmPasswordVisibility: () => setIsConfirmPasswordVisible((visible) => !visible),
    submit,
    registerWithGoogle,
    continueWithGoogle: () => requestState.showNotice('Google sign-up needs a configured Google identity provider before it can be used.'),
    goBack: () => navigation.replace('Welcome'),
    goToLogin: () => navigation.replace('Login'),
  };
}
