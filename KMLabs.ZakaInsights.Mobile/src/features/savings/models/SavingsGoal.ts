import type { SavingsTarget } from './SavingsTarget';

export interface SavingsGoal {
  id: number;
  accountNumber: string;
  accountName: string;
  name: string;
  status: string;
  targetAmount: number;
  savedAmount: number;
  openingBalance: number;
  closingBalance: number | null;
  allocationBudget: number;
  autoCommitAllocations: boolean;
  createdAtUtc: string;
  completedAtUtc: string | null;
  startDate: string;
  targetDate: string;
  targets: SavingsTarget[];
}
