import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';
import type { BudgetReport } from '../models/BudgetReport';
import type { ReportPeriod } from '../models/ReportPeriod';

export class BudgetReportsClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async getHistory(offset: number, signal: AbortSignal) {
    const params = new URLSearchParams({ includeHistory: 'true', historyOffset: String(offset), historyLimit: '12' });
    const response = await this.http.request('/api/reports/budgets?' + params, 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Budget history could not be loaded.', response.status);
    const payload: { success?: boolean; data?: { history: BudgetReportHistoryRow[]; historyTotalCount: number } } =
      JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const data = payload?.data;
    if (payload?.success !== true || !data || !Array.isArray(data.history) || !Number.isInteger(data.historyTotalCount)
      || data.historyTotalCount < 0 || data.history.some((row) => !row || !Number.isInteger(row.budgetId)
        || typeof row.month !== 'string' || typeof row.periodStartDate !== 'string' || typeof row.periodEndDate !== 'string'
        || ![row.target, row.spent, row.variance, row.usagePercent].every(Number.isFinite))) {
      throw new Error('Budget history was not returned.');
    }
    return data;
  }

  public async getSnapshot(period: Pick<ReportPeriod, 'id' | 'month'> | undefined, signal: AbortSignal): Promise<BudgetReport> {
    const query = period ? '?' + new URLSearchParams({ budgetPeriodId: String(period.id), budgetMonth: period.month.slice(0, 10) }) : '';
    const response = await this.http.request('/api/reports/budgets' + query, 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Budget report could not be loaded.', response.status);
    const payload: { success?: boolean; data?: BudgetReport } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const data = payload?.data;
    if (payload?.success !== true || !data || !Array.isArray(data.periods) || !Array.isArray(data.selectedPeriodItems)) {
      throw new Error('Budget report was not returned.');
    }
    if (period && (data.selectedPeriodId !== period.id || data.selectedPeriodMonth?.slice(0, 10) !== period.month.slice(0, 10))) {
      throw new Error('The requested budget period is no longer available.');
    }
    return data;
  }
}
