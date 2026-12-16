import { ApiHttpMethod } from './ApiHttpMethod';

export type ApiHttpBody = FormData | string | ArrayBuffer;

export interface ApiHttpRequest {
  body?: ApiHttpBody;
  headers: Record<string, string>;
  method: ApiHttpMethod;
  signal: AbortSignal;
  url: string;
}
