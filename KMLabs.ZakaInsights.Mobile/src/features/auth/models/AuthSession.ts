import { AuthProfile } from './AuthApiTypes';

export interface AuthSession {
  accessToken: string;
  expiresAt: string;
  /** Absent in sessions written by older Mobile builds. */
  refreshToken?: string;
  refreshExpiresAt?: string;
  profile: AuthProfile;
}
