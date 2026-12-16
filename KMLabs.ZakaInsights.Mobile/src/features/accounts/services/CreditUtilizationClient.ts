import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { CreditUtilization } from '../models/CreditUtilization';
import { creditTarget, isEligibleCreditAccount } from '../viewmodels/creditUtilization';
import type { CreditAccountIdentity } from '../viewmodels/creditUtilization';

export class CreditUtilizationClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public get(account: CreditAccountIdentity, signal: AbortSignal) {
    return this.request(this.path(account) + '/credit-utilization', 'GET', undefined, signal);
  }

  public getCombined(accounts: CreditAccountIdentity[], signal: AbortSignal) {
    if (!accounts.length || accounts.some((account) => !isEligibleCreditAccount(account))) {
      throw new Error('Choose eligible credit accounts.');
    }
    return this.request('/api/financial-data/credit-utilization/combined', 'POST',
      { accounts: accounts.map(({ provider, accountNumber }) => ({ provider, accountNumber })) }, signal);
  }

  public updateTarget(account: CreditAccountIdentity, targetPercent: number, signal: AbortSignal) {
    if (creditTarget(String(targetPercent)) === undefined) throw new Error('Invalid utilization target.');
    return this.request(this.path(account) + '/credit-utilization-target', 'PUT', { targetPercent }, signal);
  }

  private path(account: CreditAccountIdentity): string {
    if (!isEligibleCreditAccount(account)) throw new Error('Credit utilization is not available for this account.');
    return '/api/financial-data/providers/' + encodeURIComponent(account.provider) + '/accounts/' + encodeURIComponent(account.accountNumber);
  }

  private async request(path: string, method: 'GET' | 'PUT' | 'POST', body: unknown, signal: AbortSignal): Promise<CreditUtilization> {
    const response = await this.http.request(path, method, body, signal);
    if (!response.ok) throw new ApiHttpError('Credit utilization could not be loaded or saved.', response.status);
    const payload: { success?: boolean; data?: CreditUtilization } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const data = payload?.data;
    if (payload?.success !== true || !data || !Number.isFinite(data.creditLimit) || !Array.isArray(data.points)
      || data.points.some((row) => !row || typeof row.date !== 'string' || !Number.isFinite(row.utilizedAmount) || !Number.isFinite(row.creditLimit))) {
      throw new Error('Credit utilization was not returned by the API.');
    }
    return data;
  }
}
