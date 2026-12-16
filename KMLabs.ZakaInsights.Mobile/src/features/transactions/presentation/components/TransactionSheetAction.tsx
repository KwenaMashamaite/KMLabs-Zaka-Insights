import type { ComponentProps } from 'react';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import type { TransactionRecord } from '../../models/TransactionRecord';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';

type TransactionSheetActionProps = Omit<ComponentProps<typeof SheetAction>, 'style'> & { transaction: TransactionRecord };

export function TransactionSheetAction({ transaction, hint, ...action }: TransactionSheetActionProps) {
  const { themeMode } = useAppTheme();
  const match = transferMatchPresentation(transaction, themeMode);
  const description = [hint, match?.label].filter(Boolean).join(' · ');
  return <SheetAction {...action} hint={description || undefined} style={match?.style} />;
}
