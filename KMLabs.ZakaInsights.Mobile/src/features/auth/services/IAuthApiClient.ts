import { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';

export interface IAuthApiClient {
  register(
    request: { name: string; surname: string; email: string; password: string },
    signal: AbortSignal,
  ): Promise<string>;
  verifyEmail(
    request: { email: string; code: string },
    signal: AbortSignal,
  ): Promise<AuthTokenResponse>;
  login(
    request: { email: string; password: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse>;
  getGoogleAvailability(signal: AbortSignal): Promise<boolean>;
  googleLogin(request: { idToken: string }, signal: AbortSignal): Promise<AuthSignInResponse>;
  googleRegister(request: { idToken: string }, signal: AbortSignal): Promise<AuthSignInResponse>;
  verifySignInOtp(
    request: { otpChallengeId: string; code: string },
    signal: AbortSignal,
  ): Promise<AuthTokenResponse>;
  resendSignInOtp(
    request: { otpChallengeId: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse>;
  requestPasswordReset(request: { email: string }, signal: AbortSignal): Promise<string>;
  resetPassword(
    request: { email: string; code: string; password: string },
    signal: AbortSignal,
  ): Promise<string>;
}
