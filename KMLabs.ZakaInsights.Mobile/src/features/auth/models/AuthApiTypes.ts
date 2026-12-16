export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}

export interface AuthProfile {
  id: string;
  name: string;
  surname: string;
  email: string;
  emailVerified: boolean;
}

export interface AuthTokenResponse {
  accessToken: string;
  expiresAt: string;
  /** Absent in sessions written by older Mobile builds. */
  refreshToken?: string;
  refreshExpiresAt?: string;
  profile: AuthProfile;
}

export interface AuthSignInResponse {
  requiresOtp: boolean;
  maskedEmail: string;
  otpChallengeId?: string | null;
  otpExpiresAt?: string | null;
  otpCodeLength: number;
  token?: AuthTokenResponse | null;
}

/** Persists a verified session and runs optional setup before the authenticated UI is shown. */
export type AuthSessionActivator = (token: AuthTokenResponse, beforeActivation?: () => Promise<void>) => Promise<void>;
