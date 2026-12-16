import { fetch as expoFetch } from 'expo/fetch';
import { API_BASE_URL } from '../../config/apiConfig';
import { ApiHttpError } from './ApiHttpError';
import { IApiRequestInterceptor } from './interceptors/IApiRequestInterceptor';
import { ApiHttpRequest } from './models/ApiHttpRequest';
import { ApiHttpMethod } from './models/ApiHttpMethod';
import { ApiHttpResponse } from './models/ApiHttpResponse';
import { ApiHttpBinaryResponse } from './models/ApiHttpBinaryResponse';

function chatReferenceHeaders(path: string): Record<string, string> {
  if (path !== '/api/agent/chat' && path !== '/api/agent/chat/stream') return {};
  const origin = { 'X-Zaka-Client-Origin': 'mobile' };
  try {
    if (typeof globalThis.crypto?.getRandomValues !== 'function') return origin;
    const bytes = globalThis.crypto.getRandomValues(new Uint8Array(16));
    const value = Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('');
    return { ...origin, 'X-Zaka-Chat-Ref': value };
  } catch {
    return origin; // The backend still creates a support reference.
  }
}

export class ApiHttpClient {
  public constructor(private readonly interceptors: readonly IApiRequestInterceptor[]) {}

  public async request(path: string, method: ApiHttpMethod, body: unknown, signal: AbortSignal): Promise<ApiHttpResponse> {
    const request = this.intercept({
      body: body === undefined ? undefined : JSON.stringify(body),
      headers: {
        Accept: 'application/json',
        ...chatReferenceHeaders(path),
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      },
      method,
      signal,
      url: this.buildApiUrl(path),
    });

    try {
      const response = await fetch(request.url, {
        body: request.body as BodyInit | undefined,
        headers: request.headers,
        method: request.method,
        signal: request.signal,
      });

      return {
        body: await response.text(),
        contentType: response.headers.get('content-type') ?? '',
        ok: response.ok,
        status: response.status,
        statusText: response.statusText,
        traceReference: response.headers.get('X-Zaka-Chat-Ref') ?? undefined,
      };
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      throw new ApiHttpError(
        `Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`,
        0,
      );
    }
  }

  /** Posts JSON with the normal authorization interceptors and preserves the response stream. */
  public async requestJsonLines(path: string, body: unknown, signal: AbortSignal) {
    const request = this.intercept({
      body: JSON.stringify(body),
      headers: { Accept: 'application/x-ndjson', 'Content-Type': 'application/json', ...chatReferenceHeaders(path) },
      method: 'POST',
      signal,
      url: this.buildApiUrl(path),
    });

    try {
      return await expoFetch(request.url, {
        body: request.body as string,
        headers: request.headers,
        method: request.method,
        signal: request.signal,
      });
    } catch (error) {
      if (signal.aborted) throw error;
      throw new ApiHttpError('Unable to connect to Financial chat.', 0);
    }
  }

  public async requestAudio(path: string, body: ArrayBuffer, signal: AbortSignal): Promise<ApiHttpResponse> {
    const request = this.intercept({
      body,
      headers: { Accept: 'application/json', 'Content-Type': 'audio/wav' },
      method: 'POST',
      signal,
      url: this.buildApiUrl(path),
    });

    try {
      const response = await expoFetch(request.url, {
        body: request.body as ArrayBuffer,
        headers: request.headers,
        method: request.method,
        signal: request.signal,
      });
      return {
        body: await response.text(),
        contentType: response.headers.get('content-type') ?? '',
        ok: response.ok,
        status: response.status,
        statusText: response.statusText,
      };
    } catch (error) {
      if (signal.aborted) throw error;
      throw new ApiHttpError('Unable to reach Financial chat to transcribe the recording.', 0);
    }
  }

  public async requestBytes(path: string, signal: AbortSignal): Promise<ApiHttpBinaryResponse> {
    const request = this.intercept({
      headers: { Accept: 'application/pdf' },
      method: 'GET',
      signal,
      url: this.buildApiUrl(path),
    });

    try {
      const response = await fetch(request.url, {
        headers: request.headers,
        method: request.method,
        signal: request.signal,
      });

      return {
        body: await response.arrayBuffer(),
        contentType: response.headers.get('content-type') ?? '',
        ok: response.ok,
        status: response.status,
        statusText: response.statusText,
      };
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      throw new ApiHttpError(
        `Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`,
        0,
      );
    }
  }

  public requestMultipart(path: string, body: FormData, signal: AbortSignal): Promise<ApiHttpResponse> {
    const request = this.intercept({
      body,
      headers: { Accept: 'application/json' },
      method: 'POST',
      signal,
      url: this.buildApiUrl(path),
    });

    return new Promise<ApiHttpResponse>((resolve, reject) => {
      const xhr = new XMLHttpRequest();
      let settled = false;

      const abortRequest = () => {
        xhr.abort();
      };

      const cleanup = () => {
        signal.removeEventListener('abort', abortRequest);
      };

      const finish = (callback: () => void) => {
        if (settled) {
          return;
        }

        settled = true;
        cleanup();
        callback();
      };

      xhr.open(request.method, request.url);
      Object.entries(request.headers).forEach(([name, value]) => {
        xhr.setRequestHeader(name, value);
      });
      xhr.timeout = 120000;

      xhr.onload = () => {
        finish(() => resolve({
          body: xhr.responseText,
          contentType: xhr.getResponseHeader('content-type') ?? '',
          ok: xhr.status >= 200 && xhr.status < 300,
          status: xhr.status,
          statusText: xhr.statusText,
        }));
      };

      xhr.onerror = () => {
        finish(() => reject(new ApiHttpError(
          `Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`,
          0,
        )));
      };

      xhr.ontimeout = () => {
        finish(() => reject(new ApiHttpError('The request timed out. Check the connection and try again.', 0)));
      };

      xhr.onabort = () => {
        if (signal.aborted) {
          finish(() => reject(new DOMException('The request was cancelled.', 'AbortError')));
          return;
        }

        finish(() => reject(new ApiHttpError('The request was cancelled.', 0)));
      };

      signal.addEventListener('abort', abortRequest, { once: true });

      if (signal.aborted) {
        abortRequest();
        return;
      }

      xhr.send(request.body);
    });
  }

  private buildApiUrl(path: string): string {
    const separator = path.includes('?') ? '&' : '?';
    return `${API_BASE_URL}${path}${separator}ngrok-skip-browser-warning=true`;
  }

  private intercept(request: ApiHttpRequest): ApiHttpRequest {
    return this.interceptors.reduce(
      (currentRequest, interceptor) => interceptor.intercept(currentRequest),
      request,
    );
  }
}
