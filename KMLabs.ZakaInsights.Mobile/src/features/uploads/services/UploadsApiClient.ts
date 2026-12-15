import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import { DocumentPasswordStatus, UpdateDocumentPasswordRequest, UploadApiResponse, UploadFile, UploadFileResult, UploadMode } from '../models/UploadApiTypes';
import { IUploadsApiClient } from './IUploadsApiClient';
import { parseUploadAcknowledgement } from './uploadBatch';
import { queueFileType } from '../models/uploadQueue';
import { supportsUploadProvider } from '../models/uploadOptions';

export class UploadsApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(message);
    this.name = 'UploadsApiError';
    this.statusCode = statusCode;
  }
}

export class UploadsApiClient implements IUploadsApiClient {
  public constructor(private readonly httpClient: ApiHttpClient) {}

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
    if (!supportsUploadProvider(mode, providerId)) throw new UploadsApiError('This provider does not support the selected upload type.', 400);
    const type = queueFileType(mode, file);
    if (!type) throw new UploadsApiError('This file format is not supported for the selected upload type.', 400);
    const formData = new FormData();
    formData.append('file', {
      uri: file.uri,
      name: file.name,
      type,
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
    try {
      const response = await this.httpClient.request(path, method, body, signal);
      const payload = await this.readResponse<T>(response);

      if (!response.ok || !payload.success) {
        throw new UploadsApiError(payload.message || 'The upload request could not be completed.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      if (error instanceof UploadsApiError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new UploadsApiError(error.message, error.statusCode);
      }

      throw new UploadsApiError('The upload request could not be completed.', 0);
    }
  }

  private async requestMultipart(path: string, body: FormData, signal: AbortSignal): Promise<UploadApiResponse<unknown>> {
    try {
      const response = await this.httpClient.requestMultipart(path, body, signal);
      const payload = parseUploadAcknowledgement(response.body);
      if (!response.ok) {
        throw new UploadsApiError(payload?.message || 'The server did not acknowledge the import.', response.status);
      }
      if (!payload) {
        throw new UploadsApiError('The server did not confirm the import.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      if (error instanceof UploadsApiError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new UploadsApiError(error.message, error.statusCode);
      }

      throw new UploadsApiError('The file could not be imported.', 0);
    }
  }

  private async readResponse<T>(response: ApiHttpResponse): Promise<UploadApiResponse<T>> {
    return this.parseResponseBody(response.body, response.status, response.statusText, response.contentType);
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

  private requireData<T>(response: UploadApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new UploadsApiError(message, 200);
    }

    return response.data;
  }
}
