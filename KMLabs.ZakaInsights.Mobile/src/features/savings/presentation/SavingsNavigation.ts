import type { SavingsGoal } from '../models/SavingsGoal';

export type SavingsStackParamList = {
  Current: undefined;
  GoalForm: { accountKey: string | null; goal?: SavingsGoal };
  GoalDetail: { id: number; accountKey: string | null; linkedTargetId?: number };
};
