import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { ApiResponse, AuthProfile } from '../models/AuthApiTypes';
import { AuthSession } from '../models/AuthSession';
import { authTokenStore } from './AuthTokenStore';
import { isAuthProfile, restoreAuthSession } from './restoreAuthSession';

const verificationTimeoutMs = 15000;

async function verifyProfile(accessToken: string): Promise<AuthProfile | null> {
  const client = createAuthenticatedApiHttpClient(accessToken);
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), verificationTimeoutMs);

  try {
    const response = await client.request('/api/auth/profile', 'GET', undefined, controller.signal);

    if (response.status === 401 || response.status === 403) {
      return null;
    }

    if (!response.ok) {
      throw new Error('The session could not be verified.');
    }

    const payload = JSON.parse(response.body.replace(/^\uFEFF/, '').trim()) as ApiResponse<unknown>;

    if (!payload.success || !isAuthProfile(payload.data)) {
      throw new Error('The session could not be verified.');
    }

    return payload.data;
  } finally {
    clearTimeout(timeout);
  }
}

export function restoreSavedSession(): Promise<AuthSession | null> {
  return restoreAuthSession({
    read: () => authTokenStore.read(),
    clear: () => authTokenStore.clear(),
    verify: verifyProfile,
    now: Date.now,
  });
}
