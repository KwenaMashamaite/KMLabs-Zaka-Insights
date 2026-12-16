import { AppError } from '../../../shared/errors/AppError';
import { toAppError } from '../../../shared/errors/errors';
import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { BudgetsApiClient } from '../../budgets/services/BudgetsApiClient';
import type { Budget } from '../../budgets/models/Budget';
import { SavingsApiClient } from '../../savings/services/SavingsApiClient';
import type { SavingsGoal } from '../../savings/models/SavingsGoal';
import { TransactionsApiClient } from '../../transactions/services/TransactionsApiClient';
import { buildProviderTransactionQueries, createTransactionFilter, dateRangeFilter, monthKey, uniqueProviders } from '../../transactions/viewmodels/transactionFormatting';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import { sameInsightScope } from '../viewmodels/insightScope';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { TransactionSummary } from '../../transactions/models/TransactionSummary';
import type { InsightsLoanOverview } from '../models/InsightsLoanOverview';

interface OverviewSources {
  accounts: TransactionAccount[];
  loans: InsightsLoanOverview;
  budget: { active: Budget | null; offTrack: boolean };
  goals: SavingsGoal[];
  summaries: TransactionSummary[];
}

type Source = keyof OverviewSources;
export type InsightsSnapshot = Partial<OverviewSources> & { month: string; scope: TransactionFilterState; unavailable: Source[]; partialFailure?: AppError };

export class InsightsOverviewClient {
  private readonly transactions: TransactionsApiClient;
  private readonly budgets: BudgetsApiClient;
  private readonly savings: SavingsApiClient;

  public constructor(private readonly http: ApiHttpClient) {
    this.transactions = new TransactionsApiClient(http);
    this.budgets = new BudgetsApiClient(http);
    this.savings = new SavingsApiClient(http);
  }

  public async load(signal: AbortSignal, previous?: InsightsSnapshot, requested?: TransactionFilterState): Promise<InsightsSnapshot> {
    const today = new Date();
    const month = monthKey(today);
    const todayKey = month + '-' + String(today.getDate()).padStart(2, '0');
    const scope = requested ?? createTransactionFilter(month);
    const inScope = previous && sameInsightScope(previous.scope, scope);
    const unavailable: Source[] = [];
    let partialFailure: AppError | undefined;
    const cached: Partial<OverviewSources> = previous ?? {};

    async function read<K extends Source>(source: K, operation: () => Promise<OverviewSources[K]>): Promise<OverviewSources[K] | undefined> {
      try {
        return await operation();
      } catch (error) {
        const failure = toAppError(error);
        if (signal.aborted || failure.kind === 'cancelled' || failure.kind === 'sessionExpired') throw error;
        if (!partialFailure || failure.isConnectivity) partialFailure = failure;
        unavailable.push(source);
        return (source === 'summaries' && !inScope) || (source === 'budget' && previous?.month !== month) ? undefined : cached[source];
      }
    }

    const [accounts, loans, budget, goals] = await Promise.all([
      read('accounts', () => this.transactions.getAccounts(signal)),
      read('loans', () => this.loans(signal)),
      read('budget', async () => {
        const budgets = await this.budgets.getBudgets(signal);
        const active = budgets.filter((item) => item.periodStartDate.slice(0, 10) <= todayKey && item.periodEndDate.slice(0, 10) >= todayKey)
          .sort((a, b) => b.month.localeCompare(a.month))[0] ?? null;
        if (!active) return { active, offTrack: false };
        const items = await this.budgets.getBudgetItems(active.month.slice(0, 7) + '-01', undefined, signal);
        return { active, offTrack: items.some((item) => item.budgetId === active.id && !item.isComponent && item.remainingAmount < 0) };
      }),
      read('goals', () => this.savings.getGoals(signal)),
    ]);

    let summaries: TransactionSummary[] | undefined;
    if (!unavailable.includes('accounts') && accounts?.length) {
      summaries = await read('summaries', async () => {
        const providers = scope.providers.length ? scope.providers : uniqueProviders(accounts);
        const queries = buildProviderTransactionQueries(accounts, providers, dateRangeFilter(scope), scope.accountSelections);
        if (!queries.length) return [];
        return (await this.transactions.queryTransactions(queries, signal)).summaries;
      });
    } else if (unavailable.includes('accounts')) {
      unavailable.push('summaries');
      summaries = inScope ? previous?.summaries : undefined;
    }

    if (unavailable.length === 5) throw partialFailure ?? new AppError('unexpected');
    return { month, scope, accounts, loans, budget, goals, summaries, unavailable, partialFailure };
  }

  private async loans(signal: AbortSignal): Promise<InsightsLoanOverview> {
    const response = await this.http.request('/api/loans', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Debt overview could not be loaded.', response.status);
    const data = JSON.parse(response.body).data as InsightsLoanOverview | undefined;
    if (!data || !Number.isFinite(data.totalDebt) || !Array.isArray(data.categories)) throw new Error('Debt overview was not returned.');
    return data;
  }
}
