import { API_BASE_URL } from '../../../config/apiConfig';
import { DocumentPasswordStatus, UpdateDocumentPasswordRequest, UploadApiResponse, UploadFile, UploadFileResult, UploadMode } from '../models/UploadApiTypes';
import { IUploadsApiClient } from './IUploadsApiClient';

export class UploadsApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(message);
    this.name = 'UploadsApiError';
    this.statusCode = statusCode;
  }
}

export class UploadsApiClient implements IUploadsApiClient {
  public constructor(private readonly accessToken: string) {}

  public async getDocumentPasswordStatus(signal: AbortSignal): Promise<DocumentPasswordStatus> {
    return this.requireData(await this.request<DocumentPasswordStatus>('/api/settings/document-password', 'GET', undefined, signal), 'The document password status was not returned by the API.');
  }

  public async updateDocumentPassword(request: UpdateDocumentPasswordRequest, signal: AbortSignal): Promise<DocumentPasswordStatus> {
    return this.requireData(await this.request<DocumentPasswordStatus>('/api/settings/document-password', 'PUT', request, signal), 'The document password status was not returned by the API.');
  }

  public async requestDocumentPasswordResetCode(signal: AbortSignal): Promise<string> {
    return (await this.request<boolean>('/api/settings/document-password/reset-code', 'POST', {}, signal)).message;
  }

  public async uploadFile(mode: UploadMode, providerId: string, file: UploadFile, signal: AbortSignal): Promise<UploadFileResult> {
    const formData = new FormData();
    formData.append('file', {
      uri: file.uri,
      name: file.name,
      type: file.mimeType || (mode === 'transactions' ? 'text/csv' : 'application/pdf'),
    } as unknown as Blob);

    const response = await this.requestMultipart(this.getUploadPath(mode, providerId), formData, signal);
    return { fileName: file.name, success: response.success, message: response.message };
  }

  private getUploadPath(mode: UploadMode, providerId: string): string {
    if (mode === 'statements') {
      return `/api/${encodeURIComponent(providerId)}-bank/statements/import/pdf`;
    }

    if (mode === 'transactions') {
      return `/api/${encodeURIComponent(providerId)}-bank/transactions/import/csv`;
    }

    return `/api/salary/payslips/import/${encodeURIComponent(providerId)}`;
  }

  private async request<T>(path: string, method: 'GET' | 'POST' | 'PUT', body: unknown, signal: AbortSignal): Promise<UploadApiResponse<T>> {
    let response: Response;

    try {
      response = await fetch(this.buildApiUrl(path), {
        method,
        headers: {
          Accept: 'application/json',
          ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
          Authorization: `Bearer ${this.accessToken}`,
          'ngrok-skip-browser-warning': 'true',
        },
        ...(body === undefined ? {} : { body: JSON.stringify(body) }),
        signal,
      });
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      throw new UploadsApiError(`Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`, 0);
    }

    const payload = await this.readResponse<T>(response);
    if (!response.ok || !payload.success) {
      throw new UploadsApiError(payload.message || 'The upload request could not be completed.', response.status);
    }

    return payload;
  }

  private async requestMultipart(path: string, body: FormData, signal: AbortSignal): Promise<UploadApiResponse<unknown>> {
    return new Promise<UploadApiResponse<unknown>>((resolve, reject) => {
      const xhr = new XMLHttpRequest();
      let settled = false;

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

      const abortRequest = () => {
        xhr.abort();
      };

      xhr.open('POST', this.buildApiUrl(path));
      xhr.setRequestHeader('Accept', 'application/json');
      xhr.setRequestHeader('Authorization', `Bearer ${this.accessToken}`);
      xhr.setRequestHeader('ngrok-skip-browser-warning', 'true');
      xhr.timeout = 120000;

      xhr.onload = () => {
        try {
          const payload = this.parseResponseBody<unknown>(
            xhr.responseText,
            xhr.status,
            xhr.statusText,
            xhr.getResponseHeader('content-type') ?? '',
          );

          if (xhr.status < 200 || xhr.status >= 300 || !payload.success) {
            finish(() => reject(new UploadsApiError(payload.message || 'The file could not be imported.', xhr.status)));
            return;
          }

          finish(() => resolve(payload));
        } catch (error) {
          finish(() => reject(error));
        }
      };

      xhr.onerror = () => {
        finish(() => reject(new UploadsApiError(`Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`, 0)));
      };

      xhr.ontimeout = () => {
        finish(() => reject(new UploadsApiError('The upload request timed out. Check the connection and try again.', 0)));
      };

      xhr.onabort = () => {
        if (signal.aborted) {
          finish(() => reject(new DOMException('The upload request was cancelled.', 'AbortError')));
          return;
        }

        finish(() => reject(new UploadsApiError('The upload request was cancelled.', 0)));
      };

      signal.addEventListener('abort', abortRequest, { once: true });
      xhr.send(body);
    });
  }

  private async readResponse<T>(response: Response): Promise<UploadApiResponse<T>> {
    return this.parseResponseBody(await response.text(), response.status, response.statusText, response.headers.get('content-type') ?? '');
  }

  private parseResponseBody<T>(raw: string, status: number, statusText: string, contentType: string): UploadApiResponse<T> {
    const normalized = raw.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { success: status >= 200 && status < 300, message: statusText };
    }

    try {
      return JSON.parse(normalized) as UploadApiResponse<T>;
    } catch {
      if (contentType.includes('text/html') || normalized.startsWith('<')) {
        throw new UploadsApiError(`The API returned an HTML response (HTTP ${status}). Check the ngrok tunnel and API status.`, status);
      }

      throw new UploadsApiError(`The API returned an invalid response (HTTP ${status}).`, status);
    }
  }

  private buildApiUrl(path: string): string {
    const separator = path.includes('?') ? '&' : '?';
    return `${API_BASE_URL}${path}${separator}ngrok-skip-browser-warning=true`;
  }

  private requireData<T>(response: UploadApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new UploadsApiError(message, 200);
    }

    return response.data;
  }
}
