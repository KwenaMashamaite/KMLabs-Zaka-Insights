import { useCallback, useEffect, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { authApiClient } from '../services/AuthApiClient';
import { resetPasswordAccount } from '../services/passwordRecovery';
import { defaultOtpCodeLength, maskEmail, normalizePasswordResetCode, PasswordResetErrors, validatePasswordReset } from './authValidation';
import { usePasswordRecoveryRequests } from './usePasswordRecoveryRequests';

interface UseResetPasswordViewModelOptions {
  email: string;
  navigation: AuthStackNavigation;
}

export function useResetPasswordViewModel({ email, navigation }: UseResetPasswordViewModelOptions) {
  const [code, setCodeState] = useState('');
  const [password, setPasswordState] = useState('');
  const [confirmPassword, setConfirmPasswordState] = useState('');
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [isConfirmPasswordVisible, setIsConfirmPasswordVisible] = useState(false);
  const [errors, setErrors] = useState<PasswordResetErrors>({});
  const [codeRejected, setCodeRejected] = useState(false);
  const [succeeded, setSucceeded] = useState(false);
  const requests = usePasswordRecoveryRequests();

  useEffect(() => {
    if (requests.feedback?.codeInvalid) {
      setCodeRejected(true);
    }
  }, [requests.feedback]);

  const setCode = useCallback((value: string) => {
    setCodeState(normalizePasswordResetCode(value));
    setCodeRejected(false);
    setErrors((current) => ({ ...current, code: undefined }));
    requests.clearFeedback();
  }, [requests.clearFeedback]);

  const setPassword = useCallback((value: string) => {
    setPasswordState(value);
    setErrors((current) => ({ ...current, password: undefined, confirmPassword: undefined }));
    if (!codeRejected) {
      requests.clearFeedback();
    }
  }, [codeRejected, requests.clearFeedback]);

  const setConfirmPassword = useCallback((value: string) => {
    setConfirmPasswordState(value);
    setErrors((current) => ({ ...current, confirmPassword: undefined }));
    if (!codeRejected) {
      requests.clearFeedback();
    }
  }, [codeRejected, requests.clearFeedback]);

  const submit = useCallback(async () => {
    if (codeRejected || succeeded) {
      return;
    }

    const nextErrors = validatePasswordReset(code, password, confirmPassword);
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) {
      return;
    }

    await requests.run('reset-password', async (signal) => {
      await resetPasswordAccount(
        { email, code, password }, signal,
        (body, requestSignal) => authApiClient.resetPassword(body, requestSignal),
        () => {
          setCodeState('');
          setPasswordState('');
          setConfirmPasswordState('');
          setIsPasswordVisible(false);
          setIsConfirmPasswordVisible(false);
          setSucceeded(true);
        },
      );
    });
  }, [code, codeRejected, confirmPassword, email, password, requests.run, succeeded]);

  const requestNewCode = useCallback(async () => {
    await requests.run('request-code', async (signal) => {
      await authApiClient.requestPasswordReset({ email }, signal);
      setCodeState('');
      setCodeRejected(false);
      setErrors((current) => ({ ...current, code: undefined }));
      requests.setNotice('If an account matches, a new code will be sent.');
    });
  }, [email, requests.run, requests.setNotice]);

  return {
    ...requests,
    maskedEmail: maskEmail(email),
    code,
    password,
    confirmPassword,
    errors,
    codeInvalid: !!errors.code || codeRejected,
    canSubmit: code.length === defaultOtpCodeLength && !!password && !!confirmPassword && !codeRejected && !succeeded,
    succeeded,
    isPasswordVisible,
    isConfirmPasswordVisible,
    setCode,
    setPassword,
    setConfirmPassword,
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    toggleConfirmPasswordVisibility: () => setIsConfirmPasswordVisible((visible) => !visible),
    submit,
    requestNewCode,
    goBack: () => {
      if (succeeded) {
        navigation.replace('Login');
      } else {
        navigation.replace('ResetCodeSent', { email });
      }
    },
    goToLogin: () => navigation.replace('Login'),
  };
}
