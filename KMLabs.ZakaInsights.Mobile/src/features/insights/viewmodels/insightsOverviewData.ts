import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import type { TransactionSummary } from '../../transactions/models/TransactionSummary';
import type { InsightsLoanOverview } from '../models/InsightsLoanOverview';

function balances(accounts: TransactionAccount[] | undefined, kind: number, kindName: string) {
  if (!accounts?.length) return null;
  const relevant = accounts.filter((account) => String(account.kind) === String(kind) || String(account.kind).toLowerCase() === kindName);
  const amounts = relevant.map((account) => account.currentBalance ?? account.availableBalance);
  return amounts.some((amount) => amount == null || !Number.isFinite(amount)) ? null
    : amounts.reduce<number>((total, amount) => total + (amount ?? 0), 0);
}

export function financialPosition(accounts: TransactionAccount[] | undefined, loans: InsightsLoanOverview | undefined, stale: boolean) {
  const cash = balances(accounts, 1, 'transactional');
  const savings = balances(accounts, 3, 'savings');
  const debt = loans && Number.isFinite(loans.totalDebt) ? loans.totalDebt : null;
  const net = !stale && cash !== null && savings !== null && debt !== null ? cash + savings - debt : null;
  return { cash, savings, debt, net };
}

export function financialMovement(summaries: TransactionSummary[] | undefined) {
  const read = (name: string) => {
    const total = summaries?.find((summary) => summary.name.toLowerCase() === name)?.total;
    return typeof total === 'number' && Number.isFinite(total) ? total : null;
  };
  return { moneyIn: read('money in'), moneyOut: read('money out'), net: read('net movement') };
}
