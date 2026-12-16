import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { PersonalAccessToken } from '../models/PersonalAccessToken';
import type { CreateTokenRequest } from '../viewmodels/tokenDraft';

const path = '/api/personal-access-tokens';
const validMetadata = (value: PersonalAccessToken) => value && Number.isInteger(value.id)
  && typeof value.name === 'string' && typeof value.tokenPrefix === 'string';

export class PersonalAccessTokenClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async list(signal: AbortSignal) {
    const data = await this.request<PersonalAccessToken[]>(signal);
    if (!Array.isArray(data) || data.some((item) => !validMetadata(item))) throw new Error('Token metadata was not returned.');
    return data;
  }

  public async create(request: CreateTokenRequest, signal: AbortSignal) {
    const data = await this.request<{ token: PersonalAccessToken; secret: string }>(signal, request);
    if (!validMetadata(data.token) || typeof data.secret !== 'string' || !data.secret) throw new Error('The token was not returned.');
    return data;
  }

  private async request<T>(signal: AbortSignal, request?: CreateTokenRequest): Promise<T> {
    const response = await this.http.request(path, request ? 'POST' : 'GET', request, signal);
    if (!response.ok) throw new ApiHttpError('Could not complete the access-token request.', response.status);
    const payload: { success?: boolean; data?: T } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload.success !== true || payload.data == null) throw new Error('The API did not confirm the request.');
    return payload.data;
  }
}
