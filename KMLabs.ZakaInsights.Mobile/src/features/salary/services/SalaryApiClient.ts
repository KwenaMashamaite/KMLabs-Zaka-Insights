import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError, AppError, errorFromHttpStatus, safeServerMessage, toAppError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import { PaySlip, SalaryApiResponse } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from './ISalaryApiClient';
import { isDocumentPasswordRequired, isPayslipPdf } from './payslipPdf';

export class SalaryApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number, public readonly documentPasswordRequired = false) {
    super(statusCode >= 400 ? errorFromHttpStatus(statusCode, message).message : safeServerMessage(message) ?? 'The request could not be completed.');
    this.name = 'SalaryApiError';
    this.statusCode = statusCode;
  }
}

export class SalaryApiClient implements ISalaryApiClient {
  public constructor(private readonly httpClient: ApiHttpClient) {}

  public async getPaySlips(signal: AbortSignal): Promise<PaySlip[]> {
    const response = await this.request<PaySlip[]>('/api/salary/payslips', 'GET', undefined, signal);
    if (response.data == null) {
      throw new SalaryApiError('Payslips were not returned by the API.', 200);
    }

    return response.data;
  }

  public async deletePaySlip(id: number, signal: AbortSignal): Promise<string> {
    return (await this.request<unknown>(`/api/salary/payslips/${id}`, 'DELETE', undefined, signal, true)).message;
  }

  public async getPaySlipDocument(documentId: number, signal: AbortSignal): Promise<ArrayBuffer> {
    try {
      const response = await this.httpClient.requestBytes(`/api/documents/stored/${documentId}`, signal);
      if (!response.ok) {
        throw new SalaryApiError('The payslip document could not be loaded.', response.status,
          isDocumentPasswordRequired(response.status, response.contentType, response.body));
      }

      if (!isPayslipPdf(response.body)) {
        throw new SalaryApiError('The stored file is not a readable PDF.', response.status);
      }
      return response.body;
    } catch (error) {
      if (error instanceof AppError || (error instanceof Error && error.name === 'AbortError')) {
        throw error;
      }

      if (error instanceof SalaryApiError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new SalaryApiError(error.message, error.statusCode);
      }

      throw toAppError(error);
    }
  }

  private async request<T>(path: string, method: 'DELETE' | 'GET', body: unknown, signal: AbortSignal, requireAcknowledgement = false): Promise<SalaryApiResponse<T>> {
    try {
      const response = await this.httpClient.request(path, method, body, signal);
      const payload = this.readResponse<T>(response);

      if (requireAcknowledgement && (!response.body.trim() || payload.success !== true || typeof payload.message !== 'string' || !payload.message.trim())) {
        throw new SalaryApiError('Deletion was not confirmed by the API.', response.status);
      }
      if (!response.ok || !payload.success) {
        throw new SalaryApiError(payload.message || 'The salary request could not be completed.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof AppError || (error instanceof Error && error.name === 'AbortError')) {
        throw error;
      }

      if (error instanceof SalaryApiError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new SalaryApiError(error.message, error.statusCode);
      }

      throw toAppError(error);
    }
  }

  private readResponse<T>(response: ApiHttpResponse): SalaryApiResponse<T> {
    const normalized = response.body.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { message: response.statusText, success: response.ok };
    }

    try {
      return JSON.parse(normalized) as SalaryApiResponse<T>;
    } catch {
      if (response.contentType.includes('text/html') || normalized.startsWith('<')) {
        throw new SalaryApiError(`The API returned an HTML response (HTTP ${response.status}). Check the ngrok tunnel and API status.`, response.status);
      }

      throw new SalaryApiError(`The API returned an invalid response (HTTP ${response.status}).`, response.status);
    }
  }
}
