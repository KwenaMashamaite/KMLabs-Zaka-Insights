import type { SavingsAllocationRequest } from '../viewmodels/savingsAllocation';
import type { SavingsTarget } from '../models/SavingsTarget';
import type { TargetWrite } from '../viewmodels/monthlyTargets';
import type { SaveSavingsGoalRequest } from '../models/SaveSavingsGoalRequest';
import type { SavingsContribution } from '../models/SavingsContribution';
import type { SavingsGoal } from '../models/SavingsGoal';
import type { SavingsAccount } from '../models/SavingsAccount';

export interface ISavingsApiClient {
  saveGoal(accountNumber: string, id: number | undefined, request: SaveSavingsGoalRequest, signal: AbortSignal): Promise<SavingsGoal>;
  saveTarget(goal: SavingsGoal, draft: TargetWrite, targetId: number | undefined, signal: AbortSignal): Promise<SavingsTarget>;
  removeTarget(goal: SavingsGoal, targetId: number, signal: AbortSignal): Promise<void>;
  commitAllocation(goal: SavingsGoal, request: SavingsAllocationRequest, signal: AbortSignal): Promise<SavingsGoal>;
  closeGoal(goal: SavingsGoal, signal: AbortSignal): Promise<SavingsGoal>;
  getGoals(signal: AbortSignal): Promise<SavingsGoal[]>;
  getContributions(signal: AbortSignal): Promise<SavingsContribution[]>;
  getAccounts(signal: AbortSignal): Promise<SavingsAccount[]>;
}
