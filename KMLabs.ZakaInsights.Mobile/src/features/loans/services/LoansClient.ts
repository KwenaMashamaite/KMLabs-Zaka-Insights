import { readLoanCreditOverview } from '../viewmodels/loanCreditHealth';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { readLoanOverview } from '../viewmodels/loanOverview';

export class LoansClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async getCreditCards(signal: AbortSignal) {
    const response = await this.http.request('/api/loans/credit-cards', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Credit-card positions could not be loaded.', response.status);
    const result: { success?: boolean; data?: unknown } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (result.success !== true) throw new Error('Credit-card positions were not returned.');
    return readLoanCreditOverview(result.data);
  }

  public async getOverview(signal: AbortSignal) {
    const response = await this.http.request('/api/loans', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('The loan overview could not be loaded.', response.status);
    const payload: { success?: boolean; data?: unknown } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true) throw new Error('Loan overview was not returned.');
    return readLoanOverview(payload.data);
  }
}
