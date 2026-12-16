import { fetch as expoFetch } from 'expo/fetch';
import { API_BASE_URL } from '../../config/apiConfig';
import { isDeviceOffline } from '../connectivity/deviceNetwork';
import { AppError } from '../errors/AppError';
import { requestFailureToAppError } from '../errors/errors';
import { waitForRequest, withAuthenticatedRequest } from './withAuthenticatedRequest';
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
  public constructor(
    private readonly interceptors: readonly IApiRequestInterceptor[],
    private readonly accessToken?: string,
  ) {}

  public request(path: string, method: ApiHttpMethod, body: unknown, signal: AbortSignal): Promise<ApiHttpResponse> {
    const reference = chatReferenceHeaders(path);
    return withAuthenticatedRequest(this.accessToken, signal, method === 'GET', (token) => {
      const request = this.prepare(path, method, signal, token, {
        Accept: 'application/json', ...reference,
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      }, body === undefined ? undefined : JSON.stringify(body));

      return this.transport(signal, 30_000, async (attempt) => {
        const response = await fetch(request.url, {
          body: request.body as BodyInit | undefined, headers: request.headers, method, signal: attempt,
        });
        return this.readText(response);
      });
    });
  }

  /** Streams an authenticated request without replaying a conversation turn. */
  public requestJsonLines(path: string, body: unknown, signal: AbortSignal) {
    const reference = chatReferenceHeaders(path);
    return withAuthenticatedRequest(this.accessToken, signal, false, (token) => {
      const request = this.prepare(path, 'POST', signal, token, {
        Accept: 'application/x-ndjson', 'Content-Type': 'application/json', ...reference,
      }, JSON.stringify(body));

      return this.transport(signal, 60_000, (attempt) => expoFetch(request.url, {
        body: request.body as string, headers: request.headers, method: request.method, signal: attempt,
      }), true);
    }, response => { void response.body?.cancel().catch(() => undefined); });
  }

  public requestAudio(path: string, body: ArrayBuffer, signal: AbortSignal): Promise<ApiHttpResponse> {
    return withAuthenticatedRequest(this.accessToken, signal, false, (token) => {
      const request = this.prepare(path, 'POST', signal, token, {
        Accept: 'application/json', 'Content-Type': 'audio/wav',
      }, body);
      return this.transport(signal, 90_000, async (attempt) => {
        const response = await expoFetch(request.url, {
          body: request.body as ArrayBuffer, headers: request.headers, method: request.method, signal: attempt,
        });
        return this.readText(response);
      });
    });
  }

  public requestBytes(path: string, signal: AbortSignal): Promise<ApiHttpBinaryResponse> {
    return withAuthenticatedRequest(this.accessToken, signal, true, (token) => {
      const request = this.prepare(path, 'GET', signal, token, { Accept: 'application/pdf' });
      return this.transport(signal, 90_000, async (attempt) => {
        const response = await fetch(request.url, { headers: request.headers, method: request.method, signal: attempt });
        return {
          body: await response.arrayBuffer(),
          contentType: response.headers.get('content-type') ?? '',
          ok: response.ok,
          status: response.status,
          statusText: response.statusText,
        };
      });
    });
  }

  public requestMultipart(path: string, body: FormData, signal: AbortSignal): Promise<ApiHttpResponse> {
    return withAuthenticatedRequest(this.accessToken, signal, false, (token) => {
      const request = this.prepare(path, 'POST', signal, token, { Accept: 'application/json' }, body);
      return this.transport(signal, 120_000, (attempt) => new Promise<ApiHttpResponse>((resolve, reject) => {
        const xhr = new XMLHttpRequest();
        if (attempt.aborted) {
          reject(new AppError('cancelled'));
          return;
        }
        const abort = () => xhr.abort();
        const finish = (callback: () => void) => {
          attempt.removeEventListener('abort', abort);
          callback();
        };

        xhr.open(request.method, request.url);
        Object.entries(request.headers).forEach(([key, value]) => xhr.setRequestHeader(key, value));
        xhr.timeout = 120_000;
        xhr.onload = () => finish(() => xhr.status === 0
          ? reject(new TypeError('Network request failed.'))
          : resolve({
            body: xhr.responseText, contentType: xhr.getResponseHeader('content-type') ?? '',
            ok: xhr.status >= 200 && xhr.status < 300, status: xhr.status, statusText: xhr.statusText,
          }));
        xhr.onerror = () => finish(() => reject(new TypeError('Network request failed.')));
        xhr.ontimeout = () => finish(() => reject(new AppError('timeout')));
        xhr.onabort = () => finish(() => reject(new AppError('cancelled')));
        attempt.addEventListener('abort', abort, { once: true });
        try {
          xhr.send(request.body);
        } catch (error) {
          finish(() => reject(error));
        }
      }));
    });
  }

  private prepare(
    path: string, method: ApiHttpMethod, signal: AbortSignal, token: string | undefined,
    headers: Record<string, string>, body?: ApiHttpRequest['body'],
  ): ApiHttpRequest {
    return this.intercept({
      body, headers: token ? { ...headers, Authorization: 'Bearer ' + token } : headers,
      method, signal, url: this.buildApiUrl(path),
    });
  }

  private async readText(response: Pick<Response, 'text' | 'headers' | 'ok' | 'status' | 'statusText'>): Promise<ApiHttpResponse> {
    return {
      body: await response.text(), contentType: response.headers.get('content-type') ?? '',
      ok: response.ok, status: response.status, statusText: response.statusText,
      traceReference: response.headers.get('X-Zaka-Chat-Ref') ?? undefined,
    };
  }

  private async transport<T>(
    signal: AbortSignal, timeout: number, send: (attempt: AbortSignal) => Promise<T>, stream = false,
  ): Promise<T> {
    const controller = new AbortController();
    const abort = () => controller.abort();
    if (signal.aborted) throw new AppError('cancelled');
    signal.addEventListener('abort', abort, { once: true });
    let timedOut = false;
    let streaming = false;
    const timer = setTimeout(() => { timedOut = true; abort(); }, timeout);
    try {
      const result = await waitForRequest(send(controller.signal), controller.signal);
      streaming = stream;
      return result;
    } catch (reason) {
      if (signal.aborted) throw new AppError('cancelled');
      if (timedOut) throw new AppError('timeout');
      if (reason instanceof AppError) throw reason;
      throw requestFailureToAppError(reason, await isDeviceOffline());
    } finally {
      clearTimeout(timer);
      // Expo's response body must keep listening to the user's Stop action.
      if (!streaming) signal.removeEventListener('abort', abort);
    }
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
