import { AuthProfile } from './AuthApiTypes';

export interface AuthSession {
  accessToken: string;
  expiresAt: string;
  /** Absent in sessions written by older Mobile builds. */
  refreshToken?: string;
  refreshExpiresAt?: string;
  /** Device-owned timestamp; never supplied by or reset from a renewal response. */
  lastInteractionAt?: number;
  profile: AuthProfile;
}
