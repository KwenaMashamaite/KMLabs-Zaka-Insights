import { confirmedAccountDeletion } from './accountDeletion';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { AuthProfile } from '../models/AuthApiTypes';
import type { UpdateProfileRequest } from '../models/UpdateProfileRequest';
import { isAuthProfile } from './restoreAuthSession';

export class ProfileApiClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>, private readonly userId: string) {}

  public getProfile(signal: AbortSignal): Promise<AuthProfile> {
    return this.request('GET', undefined, signal);
  }

  public updateProfile(input: UpdateProfileRequest, signal: AbortSignal): Promise<AuthProfile> {
    return this.request('PUT', { name: input.name, surname: input.surname }, signal);
  }

  public async deleteAccount(signal: AbortSignal): Promise<void> {
    const response = await this.http.request('/api/auth/account', 'DELETE', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Could not confirm account deletion.', response.status);
    if (!confirmedAccountDeletion(response.body)) throw new Error('Account deletion was not confirmed.');
  }

  private async request(method: 'GET' | 'PUT', body: UpdateProfileRequest | undefined, signal: AbortSignal): Promise<AuthProfile> {
    const response = await this.http.request('/api/auth/profile', method, body, signal);
    if (!response.ok) throw new ApiHttpError('Profile could not be loaded or updated.', response.status);
    const payload = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || !isAuthProfile(payload.data) || payload.data.id !== this.userId) {
      throw new Error('The profile response could not be verified.');
    }
    return payload.data;
  }
}
