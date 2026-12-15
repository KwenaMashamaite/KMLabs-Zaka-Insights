import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { ProviderTransactionQuery } from '../../transactions/models/ProviderTransactionQuery';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { homeBalance, homeCashFlow, homePeriod, homeRecent } from '../models/homeFinancialData';

type HomeClient = Pick<ITransactionsApiClient, 'getAccounts' | 'queryTransactions'>;

function abortError(): Error {
  const error = new Error('Request cancelled');
  error.name = 'AbortError';
  return error;
}

// Share the account lookup while each panel retains its own loading and retry state.
export function createHomeFinancialRequests(client: HomeClient) {
  let pending: { controller: AbortController; promise: Promise<TransactionAccount[]>; readers: number } | undefined;

  function accounts(signal: AbortSignal): Promise<TransactionAccount[]> {
    if (signal.aborted) {
      return Promise.reject(abortError());
    }

    if (!pending) {
      const controller = new AbortController();
      const flight = { controller, promise: client.getAccounts(controller.signal), readers: 0 };
      pending = flight;
      void flight.promise.then(
        () => { if (pending === flight) { pending = undefined; } },
        () => { if (pending === flight) { pending = undefined; } },
      );
    }

    const flight = pending;
    flight.readers += 1;
    return new Promise((resolve, reject) => {
      let finished = false;
      const finish = () => {
        if (finished) {
          return false;
        }
        finished = true;
        signal.removeEventListener('abort', onAbort);
        flight.readers -= 1;
        return true;
      };
      const onAbort = () => {
        if (finish()) {
          if (flight.readers === 0 && pending === flight) {
            pending = undefined;
            flight.controller.abort();
          }
          reject(abortError());
        }
      };
      signal.addEventListener('abort', onAbort, { once: true });
      void flight.promise.then(
        (value) => { if (finish()) { resolve(value); } },
        (error: unknown) => { if (finish()) { reject(error); } },
      );
    });
  }

  function queriesFor(items: TransactionAccount[], fromDate?: string, toDate?: string): ProviderTransactionQuery[] {
    const grouped = new Map<string, Set<string>>();
    items.forEach((account) => {
      if (account.provider && account.accountNumber) {
        const numbers = grouped.get(account.provider) ?? new Set<string>();
        numbers.add(account.accountNumber);
        grouped.set(account.provider, numbers);
      }
    });
    return Array.from(grouped, ([provider, numbers]) => ({
      provider,
      filter: { accountNumbers: Array.from(numbers), fromDate, toDate, sort: { sortBy: 1, direction: 2 } },
    }));
  }

  return {
    async balance(signal: AbortSignal) {
      return homeBalance(await accounts(signal));
    },
    async cashFlow(signal: AbortSignal) {
      const items = await accounts(signal);
      const period = homePeriod(items);
      if (!period) {
        return { period: null, moneyIn: null, moneyOut: null, net: null, partial: false };
      }
      const queries = queriesFor(items, period.fromDate, period.toDate);
      if (!queries.length) {
        return { period, moneyIn: null, moneyOut: null, net: null, partial: true };
      }
      const result = await client.queryTransactions(queries, signal);
      // The server summaries exclude split parents and matched transfers across providers.
      if (!Array.isArray(result.transactions) || !Array.isArray(result.summaries)) {
        throw new Error('Incomplete transaction response');
      }
      return homeCashFlow(period, result.summaries, result.transactions);
    },
    async recent(signal: AbortSignal) {
      const items = await accounts(signal);
      const queries = queriesFor(items);
      if (!queries.length) {
        return [];
      }
      const result = await client.queryTransactions(queries, signal);
      if (!Array.isArray(result.transactions)) {
        throw new Error('Incomplete transaction response');
      }
      return homeRecent(result.transactions);
    },
  };
}
