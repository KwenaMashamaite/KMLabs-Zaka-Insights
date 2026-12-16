import { confirmedImportedRemoval, importedAccountPath, importedStatementRemovalPath } from '../viewmodels/importedAccountRemoval';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { AccountIdentity } from '../models/AccountIdentity';
import { sameAccount } from '../viewmodels/accountPortfolio';

export class AccountDetailsClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async remove(account: AccountIdentity, signal: AbortSignal): Promise<void> {
    const path = importedAccountPath(account);
    if (!path) throw new Error('Account reference is unavailable.');
    const response = await this.http.request(path, 'DELETE', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Could not confirm account removal.', response.status);
    if (!confirmedImportedRemoval(response.body)) throw new Error('Account removal was not confirmed.');
  }

  public async removeStatement(account: AccountIdentity, month: string, signal: AbortSignal): Promise<void> {
    const path = importedStatementRemovalPath(account, month);
    if (!path) throw new Error('Statement identity is unavailable.');
    const response = await this.http.request(path, 'DELETE', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Could not confirm statement removal.', response.status);
    if (!confirmedImportedRemoval(response.body)) throw new Error('Statement removal was not confirmed.');
  }

  public async rename(account: AccountIdentity, draft: string, signal: AbortSignal): Promise<TransactionAccount> {
    const name = draft.trim();
    if (!name) throw new Error('Enter an account name.');
    const path = '/api/financial-data/providers/' + encodeURIComponent(account.provider) + '/accounts/' + encodeURIComponent(account.accountNumber);
    const response = await this.http.request(path, 'PUT', { name }, signal);
    if (!response.ok) throw new ApiHttpError('The account name could not be saved.', response.status);
    const payload: { success?: boolean; data?: TransactionAccount } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload.success !== true || !payload.data || typeof payload.data.name !== 'string'
      || typeof payload.data.provider !== 'string' || typeof payload.data.accountNumber !== 'string'
      || !sameAccount(payload.data, account)) throw new Error('The updated account was not returned.');
    return payload.data;
  }
}
