import type { ReactNode } from 'react';
import { Text, type StyleProp, type ViewStyle } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionRecord';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';

export function TransactionMatchPanel({ transaction, style, children }: {
  transaction: TransactionRecord;
  style?: StyleProp<ViewStyle>;
  children: ReactNode;
}) {
  const { colors, themeMode } = useAppTheme();
  const match = transferMatchPresentation(transaction, themeMode);
  return (
    <Panel style={[style, match?.style]}>
      {children}
      {match ? <Text style={[typography.compactLabel, { color: colors.muted }]}>{match.label}</Text> : null}
    </Panel>
  );
}
