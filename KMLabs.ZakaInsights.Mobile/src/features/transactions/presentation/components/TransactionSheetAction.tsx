import type { ComponentProps } from 'react';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import type { TransactionRecord } from '../../models/TransactionRecord';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';

type TransactionSheetActionProps = Omit<ComponentProps<typeof SheetAction>, 'style' | 'icon' | 'leading'> & { transaction: TransactionRecord };

export function TransactionSheetAction({ transaction, hint, ...action }: TransactionSheetActionProps) {
  const { themeMode } = useAppTheme();
  const match = transferMatchPresentation(transaction, themeMode);
  const description = [hint, bankProviderPresentation(transaction.provider).label, match?.label].filter(Boolean).join(' · ');
  return <SheetAction {...action} leading={<BankProviderIcon provider={transaction.provider} />} hint={description || undefined} style={match?.style} />;
}
