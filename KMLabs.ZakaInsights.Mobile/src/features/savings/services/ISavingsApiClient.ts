import type { SavingsAccount } from '../models/SavingsAccount';

export interface ISavingsApiClient {
  getAccounts(signal: AbortSignal): Promise<SavingsAccount[]>;
}
