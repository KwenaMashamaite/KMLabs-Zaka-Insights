import { ApiHttpRequest } from '../models/ApiHttpRequest';

export interface IApiRequestInterceptor {
  intercept(request: ApiHttpRequest): ApiHttpRequest;
}
