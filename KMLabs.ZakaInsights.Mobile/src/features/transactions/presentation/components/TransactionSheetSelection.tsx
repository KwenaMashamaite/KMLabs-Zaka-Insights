import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionRecord';
import { transferMatchPresentation } from '../../viewmodels/transferMatchPresentation';

interface TransactionSheetSelectionProps {
  transaction: TransactionRecord;
  label: string;
  description: string;
  selected: boolean;
  onPress: () => void;
}

export function TransactionSheetSelection({ transaction, label, description, selected, onPress }: TransactionSheetSelectionProps) {
  const { colors, themeMode } = useAppTheme();
  const match = transferMatchPresentation(transaction, themeMode);
  const metadata = [description, bankProviderPresentation(transaction.provider).label, match?.label].filter(Boolean).join(' · ');
  return (
    <Pressable accessibilityRole="radio" accessibilityState={{ checked: selected }}
      accessibilityLabel={label + ', ' + metadata} onPress={onPress}
      style={({ pressed }) => pressed && styles.pressed}>
      <Panel variant={selected ? 'selected' : 'default'} style={[styles.row, match?.style]}>
        <BankProviderIcon provider={transaction.provider} />
        <View style={styles.copy}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{metadata}</Text>
        </View>
        <SelectionMark selected={selected} />
      </Panel>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
