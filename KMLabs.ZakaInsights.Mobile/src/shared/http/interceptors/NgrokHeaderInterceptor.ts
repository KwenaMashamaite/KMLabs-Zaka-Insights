import { ApiHttpRequest } from '../models/ApiHttpRequest';
import { IApiRequestInterceptor } from './IApiRequestInterceptor';

export class NgrokHeaderInterceptor implements IApiRequestInterceptor {
  public intercept(request: ApiHttpRequest): ApiHttpRequest {
    return {
      ...request,
      headers: {
        ...request.headers,
        'ngrok-skip-browser-warning': 'true',
      },
    };
  }
}
