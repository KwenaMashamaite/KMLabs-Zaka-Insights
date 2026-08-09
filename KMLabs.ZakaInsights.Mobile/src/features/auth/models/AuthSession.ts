import { AuthProfile } from './AuthApiTypes';

export interface AuthSession {
  accessToken: string;
  expiresAt: string;
  profile: AuthProfile;
}
