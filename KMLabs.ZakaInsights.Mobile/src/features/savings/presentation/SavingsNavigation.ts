import type { SavingsGoal } from '../models/SavingsGoal';

export type SavingsStackParamList = {
  Current: undefined;
  Contributions: { accountKey: string | null };
  GoalForm: { accountKey: string | null; goal?: SavingsGoal };
  Goals: { accountKey: string | null };
  GoalDetail: { id: number; accountKey: string | null };
  BalanceBreakdown: { accountKey: string | null };
};
