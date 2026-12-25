import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import { dateRangeFilter } from '../../transactions/viewmodels/transactionFormatting';
import type { InsightSnapshot, InsightFlow } from '../models/FinancialInsights';
import type { TransactionRecord } from '../../transactions/models/TransactionRecord';

/** One compact server analysis per scope; a drill-down can reuse the freshly loaded result. */
export class InsightsOverviewClient {
  private cached?: { key: string; snapshot: InsightSnapshot; timestamp: number };

  public constructor(private readonly http: ApiHttpClient) {}

  public async load(signal: AbortSignal, scope: TransactionFilterState, fresh = false): Promise<InsightSnapshot> {
    const key = JSON.stringify(scope);
    if (!fresh && this.cached?.key === key && Date.now() - this.cached.timestamp < 30_000) {
      return this.cached.snapshot;
    }

    const result = await this.http.request('/api/insights/query', 'POST', this.request(scope), signal);
    if (!result.ok) throw new ApiHttpError('Financial insights could not be loaded.', result.status);
    const data = JSON.parse(result.body).data as InsightSnapshot | undefined;
    if (!data || !Array.isArray(data.findings) || !Array.isArray(data.categories) || !data.period || !data.position) {
      throw new Error('Financial insights were not returned.');
    }
    if (signal.aborted) throw new Error('Request cancelled.');
    this.cached = { key, snapshot: data, timestamp: Date.now() };
    return data;
  }

  public async transactions(scope: TransactionFilterState, flow: InsightFlow | undefined, category: string | undefined,
    merchant: string | undefined, offset: number, signal: AbortSignal): Promise<{ transactions: TransactionRecord[]; total: number; offset: number }> {
    const result = await this.http.request('/api/insights/transactions', 'POST', {
      scope: this.request(scope), flow, category, merchant, offset,
    }, signal);
    if (!result.ok) throw new ApiHttpError('Supporting transactions could not be loaded.', result.status);
    const data = JSON.parse(result.body).data;
    if (!data || !Array.isArray(data.transactions) || !Number.isFinite(data.total)) throw new Error('Supporting transactions were not returned.');
    return data;
  }

  private request(scope: TransactionFilterState) {
    const filter = dateRangeFilter(scope);
    return { fromDate: filter.fromDate, toDate: filter.toDate, filter, providers: scope.providers, accounts: scope.accountSelections ?? [], useLatestCoveredDay: !scope.fromDate && !scope.toDate };
  }
}
