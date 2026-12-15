export type SavingsStackParamList = {
  Current: undefined;
  Contributions: { accountKey: string | null };
  Goals: { accountKey: string | null };
  GoalDetail: { id: number; accountKey: string | null };
  BalanceBreakdown: { accountKey: string | null };
};
