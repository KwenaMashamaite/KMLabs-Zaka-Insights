export interface SavingsTarget {
  id: number;
  goalId: number;
  accountNumber: string;
  accountName: string;
  name: string;
  targetAmount: number;
  savedAmount: number;
  createdAtUtc: string;
  targetDate: string;
}
