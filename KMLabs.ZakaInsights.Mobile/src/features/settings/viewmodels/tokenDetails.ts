import type { PersonalAccessToken } from '../models/PersonalAccessToken';

export function accessTokenState(token: Pick<PersonalAccessToken, 'revokedAt' | 'expiresAt'>, now = Date.now()) {
  if (token.revokedAt) return 'Revoked';
  if (token.expiresAt && Date.parse(token.expiresAt) <= now) return 'Expired';
  return 'Active';
}

export function validAccessTokenId(id: number): boolean {
  return Number.isInteger(id) && id > 0 && id <= 2147483647;
}
