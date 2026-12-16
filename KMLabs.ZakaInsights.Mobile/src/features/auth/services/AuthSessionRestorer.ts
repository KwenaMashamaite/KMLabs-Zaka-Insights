import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { AppError } from '../../../shared/errors/AppError';
import { errorFromHttpStatus } from '../../../shared/errors/errors';
import type { ApiResponse, AuthProfile } from '../models/AuthApiTypes';
import { SESSION_VALIDATION_TIMEOUT_MS, withAuthNetworkDeadline } from './authLifecycle';
import { isAuthProfile } from './restoreAuthSession';

export async function verifyAuthProfile(accessToken: string, signal: AbortSignal): Promise<AuthProfile> {
  const client = createAuthenticatedApiHttpClient(accessToken);
  return withAuthNetworkDeadline(async (requestSignal) => {
    const response = await client.request('/api/auth/profile', 'GET', undefined, requestSignal);
    // A rejected refresh is handled by the session owner. A second 401 from the
    // profile endpoint alone does not prove that the newly rotated credential is invalid.
    if (response.status === 401) throw new AppError('server', {
      status: 401, safeMessage: 'Sign-in could not be confirmed. Try again.',
    });
    if (!response.ok) throw errorFromHttpStatus(response.status);

    try {
      const payload = JSON.parse(response.body.replace(/^\uFEFF/, '').trim()) as ApiResponse<unknown>;
      if (payload.success && isAuthProfile(payload.data)) return payload.data;
    } catch {
      // Invalid response, not a connectivity problem or a definitive session rejection.
    }
    throw new AppError('server');
  }, SESSION_VALIDATION_TIMEOUT_MS, signal);
}
