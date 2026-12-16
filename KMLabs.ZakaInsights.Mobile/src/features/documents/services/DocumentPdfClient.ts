import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { documentPdfPath, isDocumentPdf } from '../viewmodels/documentPdf';

export class DocumentPdfClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'requestBytes'>) {}

  public async read(identity: { id: string; isStored: boolean }, signal: AbortSignal) {
    const path = documentPdfPath(identity);
    if (!path) throw new Error('Document reference is invalid.');
    const response = await this.http.requestBytes(path, signal);
    if (!response.ok) throw new ApiHttpError('The PDF could not be loaded.', response.status);
    if (!isDocumentPdf(response.body)) throw new Error('The file is not a readable PDF.');
    return response.body;
  }
}
