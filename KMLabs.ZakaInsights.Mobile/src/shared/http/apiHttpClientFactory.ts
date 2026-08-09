import { ApiHttpClient } from './ApiHttpClient';
import { BearerTokenInterceptor } from './interceptors/BearerTokenInterceptor';
import { NgrokHeaderInterceptor } from './interceptors/NgrokHeaderInterceptor';

export function createAuthenticatedApiHttpClient(accessToken: string): ApiHttpClient {
  return new ApiHttpClient([
    new NgrokHeaderInterceptor(),
    new BearerTokenInterceptor(accessToken),
  ]);
}

export function createPublicApiHttpClient(): ApiHttpClient {
  return new ApiHttpClient([new NgrokHeaderInterceptor()]);
}
