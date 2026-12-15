export type SavingsStackParamList = {
  Current: undefined;
  Goals: { accountKey: string | null };
  GoalDetail: { id: number; accountKey: string | null };
  BalanceBreakdown: { accountKey: string | null };
};
