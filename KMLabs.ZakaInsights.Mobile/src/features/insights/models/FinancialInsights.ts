export type InsightFlow = 'moneyOut' | 'moneyIn' | 'fees';
export type InsightView = 'overview' | 'spending' | 'income' | 'categories' | 'category' | 'position';
export interface InsightPeriod { from: string; to: string; complete: boolean; hasRecords: boolean }
export interface InsightMovement { income: number; spending: number; fees: number; net: number; percentSpent: number | null }
export interface InsightMerchant { name: string; amount: number; count: number; previousAmount: number; previousCount: number }
export interface InsightCategory {
  name: string; flow: InsightFlow; current: number; previous: number | null; change: number | null; percentChange: number | null;
  count: number; previousCount: number | null; average: number | null; previousAverage: number | null;
  frequencyImpact: number | null; averageImpact: number | null; merchants: InsightMerchant[]; explanation: string;
}
export interface InsightFinding {
  type: string; category: string; title: string; explanation: string; impact: number;
  current: number | null; previous: number | null; percentChange: number | null; sentiment: 'positive' | 'risk' | 'neutral';
  priority: number; reliability: string; period: InsightPeriod; destination: string;
  categoryName?: string | null; itemId?: number | null; budgetId?: number | null; budgetMonth?: string | null;
  isProjection: boolean;
}
export interface InsightPosition {
  dataThrough: string | null; cash: number | null; savings: number | null; debt: number | null; net: number | null;
  creditLimit: number | null; availableCredit: number | null; utilization: number | null;
  debtCategories: { category: string; displayName: string; amountOwed: number; percentage: number }[];
  complete: boolean;
}
export interface InsightSnapshot {
  period: InsightPeriod; comparison: InsightPeriod; movement: InsightMovement | null; previousMovement: InsightMovement | null;
  categories: InsightCategory[]; findings: InsightFinding[]; position: InsightPosition;
  accountCount: number; allAccounts: boolean; availableMonths: string[];
}
