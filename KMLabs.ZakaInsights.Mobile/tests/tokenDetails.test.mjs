import assert from 'node:assert/strict';
import test from 'node:test';
import { accessTokenState, validAccessTokenId } from '../src/features/settings/viewmodels/tokenDetails.ts';

test('token state respects active, expired and revoked metadata and valid record IDs', () => {
  assert.equal(accessTokenState({ revokedAt: null, expiresAt: null }, 0), 'Active');
  assert.equal(accessTokenState({ revokedAt: null, expiresAt: '2025-01-01Z' }, Date.UTC(2025, 0, 2)), 'Expired');
  assert.equal(accessTokenState({ revokedAt: '2025-01-01Z', expiresAt: null }, 0), 'Revoked');
  assert.ok(validAccessTokenId(7));
  assert.equal(validAccessTokenId(1.1), false);
});
