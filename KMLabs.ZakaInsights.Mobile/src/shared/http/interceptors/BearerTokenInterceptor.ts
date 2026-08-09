import { ApiHttpRequest } from '../models/ApiHttpRequest';
import { IApiRequestInterceptor } from './IApiRequestInterceptor';

export class BearerTokenInterceptor implements IApiRequestInterceptor {
  public constructor(private readonly accessToken: string) {}

  public intercept(request: ApiHttpRequest): ApiHttpRequest {
    return {
      ...request,
      headers: {
        ...request.headers,
        Authorization: `Bearer ${this.accessToken}`,
      },
    };
  }
}
