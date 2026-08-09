import { TransactionFilter } from './TransactionFilter';

export interface ProviderTransactionQuery {
  provider: string;
  filter: TransactionFilter;
}
