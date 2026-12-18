import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { LibraryDocument } from '../models/LibraryDocument';
import { loadDocumentStorageFeatures } from './documentStorageNotice';

export class DocumentLibraryClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public storageFeatures(signal: AbortSignal): Promise<readonly unknown[]> {
    return loadDocumentStorageFeatures(this.http, signal);
  }

  public async list(signal: AbortSignal): Promise<LibraryDocument[]> {
    const response = await this.http.request('/api/documents', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Documents could not be loaded.', response.status);
    const result: { success?: boolean; data?: LibraryDocument[] } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (result?.success !== true || !Array.isArray(result.data) || result.data.some((item) => !item
      || typeof item.id !== 'string' || typeof item.name !== 'string' || typeof item.fileName !== 'string'
      || typeof item.description !== 'string' || typeof item.isStored !== 'boolean')) {
      throw new Error('Document metadata was not returned.');
    }
    return result.data;
  }
}
