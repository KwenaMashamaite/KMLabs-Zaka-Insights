import { ApiHttpMethod } from './ApiHttpMethod';

export type ApiHttpBody = FormData | string;

export interface ApiHttpRequest {
  body?: ApiHttpBody;
  headers: Record<string, string>;
  method: ApiHttpMethod;
  signal: AbortSignal;
  url: string;
}
