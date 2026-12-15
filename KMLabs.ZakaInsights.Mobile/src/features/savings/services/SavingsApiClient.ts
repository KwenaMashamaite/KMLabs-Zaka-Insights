import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { SavingsAccount } from '../models/SavingsAccount';
import type { ISavingsApiClient } from './ISavingsApiClient';

interface SavingsAccountsResponse {
  success: boolean;
  data?: SavingsAccount[] | null;
}

export class SavingsApiClient implements ISavingsApiClient {
  public constructor(private readonly http: ApiHttpClient) {}

  public async getAccounts(signal: AbortSignal): Promise<SavingsAccount[]> {
    const response = await this.http.request('/api/savings/accounts', 'GET', undefined, signal);
    if (!response.ok) {
      throw new ApiHttpError('Savings could not be loaded.', response.status);
    }

    let payload: SavingsAccountsResponse;
    try {
      payload = JSON.parse(response.body.replace(/^\uFEFF/, '').trim()) as SavingsAccountsResponse;
    } catch {
      throw new ApiHttpError('Invalid savings response.', response.status);
    }

    if (!payload || typeof payload !== 'object' || !payload.success || !Array.isArray(payload.data) ||
      payload.data.some((account) => !account || typeof account.provider !== 'string' ||
        !account.provider || typeof account.accountNumber !== 'string' || !account.accountNumber ||
        !Number.isFinite(account.currentBalance) ||
        !Number.isSafeInteger(Math.round(account.currentBalance * 100)))) {
      throw new ApiHttpError('Savings accounts were not returned by the API.', response.status);
    }

    const keys = payload.data.map((account) => JSON.stringify([account.provider, account.accountNumber]));
    if (new Set(keys).size !== keys.length) {
      throw new ApiHttpError('Duplicate savings accounts were returned.', response.status);
    }

    return payload.data;
  }
}
