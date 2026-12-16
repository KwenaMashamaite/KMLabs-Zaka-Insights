import { useCallback, useState } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';
import type { AuthSessionActivator } from '../models/AuthApiTypes';
import { authApiClient } from '../services/AuthApiClient';
import { biometricAuthService } from '../services/BiometricAuthService';
import { completeAuthenticatedSignIn } from '../services/loginBiometricPreference';
import { normalizeVerificationCode, updateSignInVerificationChallenge, VerificationFeedback, VerificationSession } from '../services/verificationCode';
import { notifyBiometricPreferenceError } from './notifyBiometricPreferenceError';
import { AuthRequestState } from './useAuthRequestState';
import { defaultOtpCodeLength } from './authValidation';
import { useVerificationExpiry } from './useVerificationExpiry';
import { useVerificationRequestState } from './useVerificationRequestState';

interface UseVerifySignInViewModelOptions {
  email: string;
  maskedEmail: string;
  otpChallengeId: string;
  otpCodeLength: number;
  otpExpiresAt: string | null;
  navigation: AuthStackNavigation;
  onAuthenticated: AuthSessionActivator;
}

export interface VerifySignInViewModel extends AuthRequestState {
  maskedEmail: string;
  code: string;
  otpCodeLength: number;
  otpExpiresAt: string | null;
  codeVerified: boolean;
  verifying: boolean;
  resending: boolean;
  canVerify: boolean;
  restartRequired: boolean;
  feedback?: VerificationFeedback;
  setCode: (value: string) => void;
  verify: () => Promise<void>;
  resend: () => Promise<void>;
  goBack: () => void;
}

export function useVerifySignInViewModel({
  otpChallengeId: initialChallengeId,
  maskedEmail,
  otpCodeLength: initialCodeLength,
  otpExpiresAt: initialExpiresAt,
  navigation,
  onAuthenticated,
}: UseVerifySignInViewModelOptions): VerifySignInViewModel {
  const [code, setCodeState] = useState('');
  const [challenge, setChallenge] = useState({
    otpChallengeId: initialChallengeId,
    otpCodeLength: initialCodeLength || defaultOtpCodeLength,
    otpExpiresAt: initialExpiresAt,
    maskedEmail,
  });
  const { otpChallengeId, otpCodeLength, otpExpiresAt } = challenge;
  const [codeVerified, setCodeVerified] = useState(false);
  const [session] = useState(() => new VerificationSession());
  const expired = useVerificationExpiry(otpExpiresAt);
  const requests = useVerificationRequestState();
  const restartRequired = !codeVerified && (expired || !otpChallengeId || !!requests.feedback?.restartRequired);
  const expiryFeedback: VerificationFeedback | undefined = restartRequired
    ? { title: 'This sign-in code has expired', message: 'Sign in again to request a new code.', restartRequired: true, codeInvalid: true }
    : undefined;

  const setCode = useCallback((value: string) => {
    setCodeState(normalizeVerificationCode(value, otpCodeLength));
    requests.clearFeedback();
  }, [otpCodeLength, requests.clearFeedback]);

  const verify = useCallback(async () => {
    if (!codeVerified && restartRequired) {
      return;
    }

    if (!codeVerified && code.length !== otpCodeLength) {
      requests.showFeedback({
        title: 'Enter the verification code',
        message: `Enter the ${otpCodeLength}-digit code from your email.`,
      });
      return;
    }

    await requests.run('verify-sign-in', async (signal) => {
      await session.complete(
        () => authApiClient.verifySignInOtp({ otpChallengeId, code }, signal),
        () => setCodeVerified(true),
        (token) => completeAuthenticatedSignIn(token, {
          rememberAccount: () => biometricAuthService.rememberAccount(),
          authenticate: (token) => signal.aborted ? Promise.resolve() : onAuthenticated(token),
          applyPreference: () => biometricAuthService.finalizePendingPreference(),
          onPreferenceError: notifyBiometricPreferenceError,
        }),
        signal,
      );
    });
  }, [code, codeVerified, onAuthenticated, otpChallengeId, otpCodeLength, restartRequired, requests.run, requests.showFeedback, session]);

  const resend = useCallback(async () => {
    if (restartRequired || codeVerified) {
      return;
    }

    await requests.run('resend-sign-in', async (signal) => {
      const result = await authApiClient.resendSignInOtp({ otpChallengeId }, signal);
      if (signal.aborted) return;
      setChallenge((current) => updateSignInVerificationChallenge(current, result));

      setCodeState('');
      requests.showNotice('Check your email for the latest code.');
    });
  }, [codeVerified, otpChallengeId, requests.run, requests.showNotice, restartRequired]);

  return {
    ...requests,
    maskedEmail: challenge.maskedEmail,
    code,
    otpCodeLength,
    otpExpiresAt,
    codeVerified,
    verifying: requests.activeOperation === 'verify-sign-in',
    resending: requests.activeOperation === 'resend-sign-in',
    canVerify: codeVerified || (!restartRequired && code.length === otpCodeLength),
    restartRequired,
    feedback: restartRequired ? (requests.feedback?.restartRequired ? requests.feedback : expiryFeedback) : requests.feedback,
    setCode,
    verify,
    resend,
    goBack: () => {
      biometricAuthService.clearPendingCredential();
      navigation.replace('Login');
    },
  };
}
