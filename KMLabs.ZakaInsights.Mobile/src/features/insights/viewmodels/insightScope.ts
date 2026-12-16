import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';

/** Never show retained movement from a different account, period or amount scope. */
export function sameInsightScope(before: TransactionFilterState | undefined, after: TransactionFilterState): boolean {
  return before !== undefined && JSON.stringify(before) === JSON.stringify(after);
}
