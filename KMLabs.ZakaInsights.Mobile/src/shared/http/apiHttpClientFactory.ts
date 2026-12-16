import { ApiHttpClient } from './ApiHttpClient';
import { NgrokHeaderInterceptor } from './interceptors/NgrokHeaderInterceptor';

export function createAuthenticatedApiHttpClient(accessToken: string): ApiHttpClient {
  return new ApiHttpClient([new NgrokHeaderInterceptor()], accessToken);
}

export function createPublicApiHttpClient(): ApiHttpClient {
  return new ApiHttpClient([new NgrokHeaderInterceptor()]);
}
