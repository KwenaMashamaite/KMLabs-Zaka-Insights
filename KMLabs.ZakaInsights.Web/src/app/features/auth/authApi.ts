import {
  api,
  apiRequest,
  type AuthProfile,
  type StoredSession,
} from "../../api/apiClient";

export interface AuthSignInResponse {
  readonly requiresOtp: boolean;
  readonly maskedEmail: string;
  readonly otpChallengeId: string | null;
  readonly otpExpiresAt: string | null;
  readonly otpCodeLength: number;
  readonly token: StoredSession | null;
}

export interface OtpChallenge {
  readonly challengeId: string;
  readonly maskedEmail: string;
  readonly expiresAt: string;
  readonly codeLength: number;
}

export const authApi = {
  login: (email: string, password: string) =>
    api.post<AuthSignInResponse>("/api/auth/login", { email, password }),
  googleLogin: (idToken: string) =>
    api.post<AuthSignInResponse>("/api/auth/google", { idToken }),
  googleRegister: (idToken: string) =>
    api.post<AuthSignInResponse>("/api/auth/google/register", { idToken }),
  register: (name: string, surname: string, email: string, password: string) =>
    api.post<unknown>("/api/auth/register", { name, surname, email, password }),
  verifyEmail: (email: string, code: string) =>
    api.post<StoredSession>("/api/auth/verify-email", { email, code }),
  verifyOtp: (otpChallengeId: string, code: string) =>
    api.post<StoredSession>("/api/auth/verify-sign-in-otp", {
      otpChallengeId,
      code,
    }),
  resendOtp: (otpChallengeId: string) =>
    api.post<AuthSignInResponse>("/api/auth/resend-sign-in-otp", {
      otpChallengeId,
    }),
  requestPasswordReset: (email: string) =>
    api.post<unknown>("/api/auth/password-reset/request", { email }),
  resetPassword: (email: string, code: string, password: string) =>
    api.post<unknown>("/api/auth/password-reset/confirm", {
      email,
      code,
      password,
    }),
  profile: () => api.get<AuthProfile>("/api/auth/profile"),
  updateProfile: (name: string, surname: string) =>
    api.put<AuthProfile>("/api/auth/profile", { name, surname }),
  refresh: () => api.post<StoredSession>("/api/auth/refresh"),
  logout: () => apiRequest<unknown>("/api/auth/logout", { method: "POST" }),
  deleteAccount: () => api.delete<unknown>("/api/auth/account"),
};
