export interface ApiHttpBinaryResponse {
  body: ArrayBuffer;
  contentType: string;
  ok: boolean;
  status: number;
  statusText: string;
}
