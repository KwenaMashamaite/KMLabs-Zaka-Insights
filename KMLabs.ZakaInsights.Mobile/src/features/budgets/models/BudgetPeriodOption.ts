import type { Budget } from './Budget';

export type BudgetPeriodOption = Pick<Budget, 'id' | 'month' | 'periodStartDate' | 'periodEndDate' | 'isFinalized' | 'fromMonth' | 'toMonth'>;
