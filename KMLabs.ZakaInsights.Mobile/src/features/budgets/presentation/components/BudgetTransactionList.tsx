import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { transactionAmountColor } from '../../../transactions/viewmodels/transactionLedgerPresentation';
import { BudgetTransaction } from '../../models/BudgetTransaction';
import { formatCurrency, formatShortDate, transactionAmount } from '../../viewmodels/budgetFormatting';

interface BudgetTransactionListProps {
  transactions: BudgetTransaction[];
  onOpen: (transaction: BudgetTransaction) => void;
}

export function BudgetTransactionList({ transactions, onOpen }: BudgetTransactionListProps) {
  const { colors } = useAppTheme();
  if (!transactions.length) {
    return <FeedbackNotice title="No matching transactions" message="No transactions matched this item for the selected period." variant="panel" tone="info" />;
  }
  return (
    <>
      {transactions.map((transaction, index) => (
        <SheetAction key={`${transaction.provider}:${transaction.date}:${index}`} leading={<BankProviderIcon provider={transaction.provider} />}
          label={transaction.description || 'Transaction'}
          value={{
            label: `${transaction.isMoneyIn ? '+' : '−'}${formatCurrency(transactionAmount(transaction.amount))}`,
            color: transactionAmountColor(transaction.isMoneyIn ? 'in' : 'out', colors),
          }}
          hint={`${formatShortDate(transaction.date)} · ${bankProviderPresentation(transaction.provider).label} · ${transaction.category || 'Uncategorised'}`}
          onPress={() => onOpen(transaction)} />
      ))}
    </>
  );
}
