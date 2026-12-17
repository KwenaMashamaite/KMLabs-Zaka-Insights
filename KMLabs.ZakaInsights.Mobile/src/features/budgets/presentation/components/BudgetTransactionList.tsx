import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LedgerTransactionCard } from '../../../transactions/presentation/components/LedgerTransactionRow';
import { BudgetTransaction } from '../../models/BudgetTransaction';

interface BudgetTransactionListProps {
  transactions: BudgetTransaction[];
}

export function BudgetTransactionList({ transactions }: BudgetTransactionListProps) {
  if (!transactions.length) {
    return <FeedbackNotice title="No matching transactions" message="No transactions matched this item for the selected period." variant="panel" tone="info" />;
  }
  return (
    <>
      {transactions.map((transaction, index) => {
        const sourceDescription = transaction.description || 'Transaction';
        const name = transaction.name?.trim();
        const date = transaction.date.slice(0, 10);
        return (
          <LedgerTransactionCard key={`${transaction.provider}:${transaction.date}:${index}`}
            description={name || sourceDescription} originalDescription={name && name !== sourceDescription ? sourceDescription : undefined}
            provider={transaction.provider} accountNumber={transaction.accountNumber} category={transaction.category || 'Uncategorised'}
            date={/^\d{4}-\d{2}-\d{2}$/.test(date) && Number.isFinite(Date.parse(date)) ? date : undefined}
            amount={Math.abs(transaction.amount)} direction={transaction.isMoneyIn ? 'in' : 'out'} />
        );
      })}
    </>
  );
}
