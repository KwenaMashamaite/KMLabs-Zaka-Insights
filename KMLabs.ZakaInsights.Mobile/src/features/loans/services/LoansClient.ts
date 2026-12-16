import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { readLoanOverview } from '../viewmodels/loanOverview';

export class LoansClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async getOverview(signal: AbortSignal) {
    const response = await this.http.request('/api/loans', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('The loan overview could not be loaded.', response.status);
    const payload: { success?: boolean; data?: unknown } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true) throw new Error('Loan overview was not returned.');
    return readLoanOverview(payload.data);
  }
}
