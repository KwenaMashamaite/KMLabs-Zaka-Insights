import type { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import type { AuthStackParamList } from '../models/AuthNavigation';

export type LoginResult =
  | { kind: 'verification'; params: AuthStackParamList['VerifySignIn'] }
  | { kind: 'session'; token: AuthTokenResponse }
  | { kind: 'invalid-challenge' }
  | { kind: 'invalid-session' };

/** Resolves the sign-in response before any biometric preference is persisted. */
export function resolveLoginResult(
  result: AuthSignInResponse,
  email: string,
  defaultCodeLength: number,
): LoginResult {
  if (result.requiresOtp) {
    if (!result.otpChallengeId) {
      return { kind: 'invalid-challenge' };
    }

    return {
      kind: 'verification',
      params: {
        email,
        maskedEmail: result.maskedEmail || email,
        otpChallengeId: result.otpChallengeId,
        otpCodeLength: result.otpCodeLength || defaultCodeLength,
        otpExpiresAt: result.otpExpiresAt ?? null,
      },
    };
  }

  return result.token ? { kind: 'session', token: result.token } : { kind: 'invalid-session' };
}