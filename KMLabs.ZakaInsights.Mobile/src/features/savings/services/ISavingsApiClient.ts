import type { SaveSavingsGoalRequest } from '../models/SaveSavingsGoalRequest';
import type { SavingsContribution } from '../models/SavingsContribution';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { SavingsAccount } from '../models/SavingsAccount';

export interface ISavingsApiClient {
  saveGoal(accountNumber: string, id: number | undefined, request: SaveSavingsGoalRequest, signal: AbortSignal): Promise<SavingsGoal>;
  closeGoal(goal: SavingsGoal, signal: AbortSignal): Promise<SavingsGoal>;
  getGoals(signal: AbortSignal): Promise<SavingsGoal[]>;
  getContributions(signal: AbortSignal): Promise<SavingsContribution[]>;
  getAccounts(signal: AbortSignal): Promise<SavingsAccount[]>;
}
