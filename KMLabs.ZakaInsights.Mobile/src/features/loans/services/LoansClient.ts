import { readCarFinanceAccounts, readCarFinanceStatements, readCarFinanceTransactions } from '../viewmodels/carFinance';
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
  /** Reads the user's owned vehicle finance agreements and latest statements. */
  public async getCarFinance(signal: AbortSignal) {
    return readCarFinanceAccounts(await this.readFinance('/api/loans/car-finance', signal));
  }

  /** Reads the statement history of one agreement. */
  public async getCarFinanceStatements(accountId: number, signal: AbortSignal) {
    return readCarFinanceStatements(await this.readFinance(`/api/loans/car-finance/${accountId}/statements`, signal), accountId);
  }

  /** Reads the transactions for one statement without downloading its PDF. */
  public async getCarFinanceTransactions(statementId: number, signal: AbortSignal) {
    return readCarFinanceTransactions(await this.readFinance(`/api/loans/car-finance/statements/${statementId}/transactions`, signal));
  }

  private async readFinance(path: string, signal: AbortSignal): Promise<unknown> {
    const response = await this.http.request(path, 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Car finance information could not be loaded.', response.status);
    const payload: { success?: boolean; data?: unknown } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true) throw new Error('Car finance information was not returned.');
    return payload.data;
  }
}
