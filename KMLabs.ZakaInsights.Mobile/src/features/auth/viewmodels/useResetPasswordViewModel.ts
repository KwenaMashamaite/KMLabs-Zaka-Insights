import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength, isValidPassword } from './authValidation';

interface UseResetPasswordViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
}

export interface ResetPasswordViewModel extends AuthRequestState {
  email: string;
  code: string;
  password: string;
  confirmPassword: string;
  isPasswordVisible: boolean;
  isConfirmPasswordVisible: boolean;
  setCode: (value: string) => void;
  setPassword: (value: string) => void;
  setConfirmPassword: (value: string) => void;
  togglePasswordVisibility: () => void;
  toggleConfirmPasswordVisibility: () => void;
  submit: () => Promise<void>;
  goBack: () => void;
}

export function useResetPasswordViewModel({ email, navigation }: UseResetPasswordViewModelOptions): ResetPasswordViewModel {
  const [code, setCodeState] = useState('');
  const [password, setPasswordState] = useState('');
  const [confirmPassword, setConfirmPasswordState] = useState('');
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [isConfirmPasswordVisible, setIsConfirmPasswordVisible] = useState(false);
  const requestState = useAuthRequestState();

  const setCode = useCallback((value: string) => {
    setCodeState(value.replace(/\D/g, '').slice(0, defaultOtpCodeLength));
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setPassword = useCallback((value: string) => {
    setPasswordState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const setConfirmPassword = useCallback((value: string) => {
    setConfirmPasswordState(value);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const submit = useCallback(async () => {
    if (code.length !== defaultOtpCodeLength) {
      requestState.showErrorMessage(`Enter the ${defaultOtpCodeLength}-digit reset code.`);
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
      await authApiClient.resetPassword({ email, code, password }, signal);
      navigation.replace('Login');
    });
  }, [code, confirmPassword, email, navigation, password, requestState, requestState.runRequest, requestState.showNotice]);

  return {
    ...requestState,
    email,
    code,
    password,
    confirmPassword,
    isPasswordVisible,
    isConfirmPasswordVisible,
    setCode,
    setPassword,
    setConfirmPassword,
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    toggleConfirmPasswordVisibility: () => setIsConfirmPasswordVisible((visible) => !visible),
    submit,
    goBack: () => navigation.replace('ResetCodeSent', { email }),
  };
}
