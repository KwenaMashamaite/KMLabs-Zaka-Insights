import type { SavingsGoal } from '../models/SavingsGoal';
import type { SavingsAccount } from '../models/SavingsAccount';

export interface ISavingsApiClient {
  getGoals(signal: AbortSignal): Promise<SavingsGoal[]>;
  getAccounts(signal: AbortSignal): Promise<SavingsAccount[]>;
}
