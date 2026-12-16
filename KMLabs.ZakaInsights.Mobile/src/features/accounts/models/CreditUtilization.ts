export interface CreditUtilization {
  creditLimit: number;
  targetPercent: number | null;
  points: { date: string; utilizedAmount: number; creditLimit: number; targetAmount: number | null }[];
}
