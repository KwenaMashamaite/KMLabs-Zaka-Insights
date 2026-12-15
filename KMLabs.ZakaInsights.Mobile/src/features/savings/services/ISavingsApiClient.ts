import type { SavingsContribution } from '../models/SavingsContribution';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { SavingsAccount } from '../models/SavingsAccount';

export interface ISavingsApiClient {
  getGoals(signal: AbortSignal): Promise<SavingsGoal[]>;
  getContributions(signal: AbortSignal): Promise<SavingsContribution[]>;
  getAccounts(signal: AbortSignal): Promise<SavingsAccount[]>;
}
