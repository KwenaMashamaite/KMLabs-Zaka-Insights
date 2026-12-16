import type { AccessTokenScope } from '../viewmodels/tokenDraft';

export type PersonalAccessToken = Record<AccessTokenScope, boolean> & {
  id: number; name: string; tokenPrefix: string; createdAt: string;
  expiresAt: string | null; revokedAt: string | null; lastUsedAt: string | null;
};
