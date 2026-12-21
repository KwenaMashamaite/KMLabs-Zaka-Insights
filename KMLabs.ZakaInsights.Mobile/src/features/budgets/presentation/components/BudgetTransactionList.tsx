import type { View } from 'react-native';
import { EmptyState } from '../../../../shared/feedback/EmptyState';
import type { TransactionRecord } from '../../../transactions/models/TransactionRecord';
import { ledgerRowKey } from '../../../transactions/viewmodels/transactionLedgerPresentation';
import { LedgerTransactionCard } from '../../../transactions/presentation/components/LedgerTransactionRow';
import type { BudgetTransaction } from '../../models/BudgetTransaction';
import { budgetTransactionLedgerRecord } from '../../viewmodels/budgetTransactionLedgerRecord';

interface BudgetTransactionListProps {
  transactions: BudgetTransaction[];
  onOpen: (transaction: TransactionRecord) => void;
  registerRow: (key: string, row: View | null) => void;
}

export function BudgetTransactionList({ transactions, onOpen, registerRow }: BudgetTransactionListProps) {
  if (!transactions.length) {
    return <EmptyState icon="receipt" compact title="No matching transactions" message="No transactions matched this item for the selected period." />;
  }
  return (
    <>
      {transactions.map((transaction, index) => {
        const record = budgetTransactionLedgerRecord(transaction);
        const key = record ? ledgerRowKey(record) : undefined;
        const name = transaction.name?.trim();
        const date = transaction.date.slice(0, 10);
        return (
          <LedgerTransactionCard key={key ? `${key}:${index}` : `${transaction.provider}:${transaction.date}:${index}`}
            description={name || transaction.description || 'Transaction'}
            provider={transaction.provider} accountNumber={transaction.accountNumber ?? record?.accountNumber} category={transaction.category || 'Uncategorised'}
            date={/^\d{4}-\d{2}-\d{2}$/.test(date) && Number.isFinite(Date.parse(date)) ? date : undefined}
            amount={Math.abs(transaction.amount)} direction={transaction.isMoneyIn ? 'in' : 'out'}
            rowRef={key ? (row) => registerRow(key, row) : undefined} onPress={record ? () => onOpen(record) : undefined} />
        );
      })}
    </>
  );
}
