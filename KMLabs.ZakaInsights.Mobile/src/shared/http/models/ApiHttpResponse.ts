export interface ApiHttpResponse {
  body: string;
  contentType: string;
  ok: boolean;
  status: number;
  statusText: string;
  traceReference?: string;
}
