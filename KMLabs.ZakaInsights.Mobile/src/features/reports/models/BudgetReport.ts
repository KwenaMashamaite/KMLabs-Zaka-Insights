import type { BudgetReportItem } from './BudgetReportItem';
import type { ReportPeriod } from './ReportPeriod';

export interface BudgetReport {
  periods: ReportPeriod[];
  selectedPeriodId?: number | null;
  selectedPeriodMonth?: string | null;
  selectedPeriodItems: BudgetReportItem[];
}
