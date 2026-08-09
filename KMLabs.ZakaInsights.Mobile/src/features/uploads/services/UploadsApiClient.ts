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
    let response: Response;

    try {
      response = await fetch(this.buildApiUrl(path), {
        method: 'POST',
        headers: {
          Accept: 'application/json',
          Authorization: `Bearer ${this.accessToken}`,
          'ngrok-skip-browser-warning': 'true',
        },
        body,
        signal,
      });
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      throw new UploadsApiError(`Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`, 0);
    }

    const payload = await this.readResponse<unknown>(response);
    if (!response.ok || !payload.success) {
      throw new UploadsApiError(payload.message || 'The file could not be imported.', response.status);
    }

    return payload;
  }

  private async readResponse<T>(response: Response): Promise<UploadApiResponse<T>> {
    const raw = await response.text();
    const normalized = raw.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { success: response.ok, message: response.statusText };
    }

    try {
      return JSON.parse(normalized) as UploadApiResponse<T>;
    } catch {
      const contentType = response.headers.get('content-type') ?? '';
      if (contentType.includes('text/html') || normalized.startsWith('<')) {
        throw new UploadsApiError(`The API returned an HTML response (HTTP ${response.status}). Check the ngrok tunnel and API status.`, response.status);
      }

      throw new UploadsApiError(`The API returned an invalid response (HTTP ${response.status}).`, response.status);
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
