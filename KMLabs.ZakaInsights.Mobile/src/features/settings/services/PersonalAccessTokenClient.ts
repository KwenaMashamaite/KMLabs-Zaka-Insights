import { validAccessTokenId } from '../viewmodels/tokenDetails';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { PersonalAccessToken } from '../models/PersonalAccessToken';
import type { CreateTokenRequest } from '../viewmodels/tokenDraft';

const path = '/api/personal-access-tokens';
const validMetadata = (value: PersonalAccessToken) => value && validAccessTokenId(value.id)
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

  public async get(id: number, signal: AbortSignal): Promise<PersonalAccessToken> {
    const data = await this.action('GET', id, signal);
    if (!validMetadata(data as PersonalAccessToken) || (data as PersonalAccessToken).id !== id) throw new Error('Token identity was not confirmed.');
    return data as PersonalAccessToken;
  }

  public async replace(id: number, signal: AbortSignal) {
    const data = await this.action('POST', id, signal) as { token?: PersonalAccessToken; secret?: string };
    if (!data?.token || !validMetadata(data.token) || data.token.id !== id || typeof data.secret !== 'string' || !data.secret) {
      throw new Error('Replacement token was not confirmed.');
    }
    return { token: data.token, secret: data.secret };
  }

  public async remove(id: number, signal: AbortSignal): Promise<void> {
    await this.action('DELETE', id, signal);
  }

  private async action(method: 'GET' | 'POST' | 'DELETE', id: number, signal: AbortSignal): Promise<unknown> {
    if (!validAccessTokenId(id)) throw new Error('Token identifier is invalid.');
    const target = path + '/' + id + (method === 'POST' ? '/revoke' : '');
    const response = await this.http.request(target, method, undefined, signal);
    if (!response.ok) throw new ApiHttpError('Could not complete the access-token request.', response.status);
    const body: { success?: boolean; data?: unknown } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (body.success !== true) throw new Error('The API did not confirm the token action.');
    return body.data;
  }

  private async request<T>(signal: AbortSignal, request?: CreateTokenRequest): Promise<T> {
    const response = await this.http.request(path, request ? 'POST' : 'GET', request, signal);
    if (!response.ok) throw new ApiHttpError('Could not complete the access-token request.', response.status);
    const payload: { success?: boolean; data?: T } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload.success !== true || payload.data == null) throw new Error('The API did not confirm the request.');
    return payload.data;
  }
}
