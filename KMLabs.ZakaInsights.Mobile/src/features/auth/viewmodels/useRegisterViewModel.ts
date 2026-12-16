import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { RegistrationErrors, RegistrationField, RegistrationFormValues } from '../models/RegistrationForm';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { authRequestFailure, authRequestWasCancelled } from '../services/authRequestFailure';
import { biometricAuthService } from '../services/BiometricAuthService';
import { RegistrationSubmission, registerPasswordAccount, registrationErrorMessage } from '../services/RegistrationSubmission';
import { AuthRequestState, useAuthRequestState } from './useAuthRequestState';
import { buildRegistrationRequest, defaultOtpCodeLength, validateRegistration } from './authValidation';

interface UseRegisterViewModelOptions {
  navigation: AuthStackNavigation;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
}

export interface RegisterViewModel extends AuthRequestState, RegistrationFormValues {
  errors: RegistrationErrors;
  canSubmit: boolean;
  isPasswordVisible: boolean;
  isConfirmPasswordVisible: boolean;
  setField: (field: RegistrationField, value: string) => void;
  togglePasswordVisibility: () => void;
  toggleConfirmPasswordVisibility: () => void;
  submit: () => Promise<RegistrationField | null>;
  registerWithGoogle: (idToken: string) => Promise<void>;
  continueWithGoogle: () => void;
  reportGoogleFailure: () => void;
  goBack: () => void;
  goToLogin: () => void;
}

const emptyForm: RegistrationFormValues = {
  name: '', surname: '', email: '', password: '', confirmPassword: '',
};

export function useRegisterViewModel({ navigation, onAuthenticated }: UseRegisterViewModelOptions): RegisterViewModel {
  const [values, setValues] = useState<RegistrationFormValues>(emptyForm);
  const [hasSubmitted, setHasSubmitted] = useState(false);
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [isConfirmPasswordVisible, setIsConfirmPasswordVisible] = useState(false);
  const [submission] = useState(() => new RegistrationSubmission());
  const requestState = useAuthRequestState();
  const errors = hasSubmitted ? validateRegistration(values) : {};

  const setField = useCallback((field: RegistrationField, value: string) => {
    setValues((current) => ({ ...current, [field]: value }));
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const completeGoogleRegistration = useCallback(async (result: AuthSignInResponse, signal: AbortSignal) => {
    if (signal.aborted) return;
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
    if (!signal.aborted) await onAuthenticated(result.token);
  }, [navigation, onAuthenticated]);

  const submit = useCallback(async (): Promise<RegistrationField | null> => {
    setHasSubmitted(true);
    const validation = validateRegistration(values);
    const firstError = (Object.keys(validation) as RegistrationField[])[0];
    if (firstError) {
      return firstError;
    }

    await submission.run(() => requestState.runRequest(async (signal) => {
      try {
        await registerPasswordAccount(
          buildRegistrationRequest(values),
          signal,
          (request, requestSignal) => authApiClient.register(request, requestSignal),
          (params) => navigation.replace('VerifyEmail', params),
        );
      } catch (error) {
        if (authRequestWasCancelled(error, signal)) return;
        const failure = authRequestFailure(error);
        if (failure.status === 409) throw new AuthApiError(registrationErrorMessage(409), 409);
        throw failure;
      }
    }));

    return null;
  }, [navigation, requestState.runRequest, submission, values]);

  const registerWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      requestState.showErrorMessage('Google did not return an identity token. Please try again.');
      return;
    }

    await submission.run(() => requestState.runRequest(async (signal) => {
      let result: AuthSignInResponse;
      try {
        result = await authApiClient.googleRegister({ idToken }, signal);
      } catch (error) {
        if (authRequestWasCancelled(error, signal)) return;
        const failure = authRequestFailure(error);
        if (failure.status === 409) throw new AuthApiError(registrationErrorMessage(409), 409);
        throw failure;
      }

      await completeGoogleRegistration(result, signal);
    }));
  }, [completeGoogleRegistration, requestState.runRequest, requestState.showErrorMessage, submission]);

  return {
    ...requestState,
    ...values,
    errors,
    canSubmit: Object.keys(errors).length === 0,
    isPasswordVisible,
    isConfirmPasswordVisible,
    setField,
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    toggleConfirmPasswordVisibility: () => setIsConfirmPasswordVisible((visible) => !visible),
    submit,
    registerWithGoogle,
    continueWithGoogle: () => requestState.showErrorMessage(
      'Google sign-up is unavailable right now. You can still create an account with your email.',
    ),
    reportGoogleFailure: () => requestState.showErrorMessage(
      'Google sign-up could not be completed. Try again or create an account with your email.',
    ),
    goBack: () => navigation.replace('Welcome'),
    goToLogin: () => navigation.replace('Login'),
  };
}
