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
