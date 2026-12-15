import type { SaveTransferRuleRequest } from '../models/SaveTransferRuleRequest';
import type { TransactionAccount } from '../models/TransactionAccount';
import type { TransactionRecord } from '../models/TransactionRecord';

type Account = Pick<TransactionAccount, 'provider' | 'accountNumber'>;

export const transferAccountKey = (account: Account) => JSON.stringify([account.provider.toLowerCase(), account.accountNumber]);

export function canPairTransferAccounts(source: Account | undefined, destination: Account | undefined, type: 0 | 1): boolean {
  return !!source && !!destination && transferAccountKey(source) !== transferAccountKey(destination)
    && (source.provider.toLowerCase() === destination.provider.toLowerCase()) === (type === 0);
}

export function transferExamples(rows: TransactionRecord[], account: Account, direction: 'out' | 'in') {
  const seen = new Set<string>();
  return rows.filter((row) => !row.isSplitParent && Number.isInteger(row.id) && row.id > 0
    && transferAccountKey(row) === transferAccountKey(account)
    && (direction === 'out' ? Number(row.moneyOut) !== 0 && row.moneyOut != null : Number(row.moneyIn) !== 0 && row.moneyIn != null))
    .sort((left, right) => right.date.localeCompare(left.date) || right.id - left.id)
    .filter((row) => {
      const key = JSON.stringify([row.description.trim().toLowerCase(), row.category.trim().toLowerCase()]);
      if (seen.has(key)) return false;
      seen.add(key);
      return true;
    });
}

export function personalTransferRequest(name: string, type: 0 | 1, source: Account, destination: Account,
  outgoing: number | undefined, incoming: number | undefined, existing: boolean, future: boolean): SaveTransferRuleRequest | undefined {
  if (!name.trim() || !canPairTransferAccounts(source, destination, type) || !outgoing || !incoming || (!existing && !future)) return undefined;
  return {
    name: name.trim(), type, sourceProvider: source.provider, sourceAccountNumber: source.accountNumber, sourceTransactionId: outgoing,
    destinationProvider: destination.provider, destinationAccountNumber: destination.accountNumber, destinationTransactionId: incoming,
    applyToExistingTransactions: existing, applyToFutureTransactions: future,
  };
}
