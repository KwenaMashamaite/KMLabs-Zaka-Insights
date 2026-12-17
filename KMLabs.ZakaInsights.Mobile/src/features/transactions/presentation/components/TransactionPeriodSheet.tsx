import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { TextField } from '../../../../shared/components/TextField';
import { spacing } from '../../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../models/TransactionApiTypes';
import { selectTransactionMonth, validatePeriod } from '../../viewmodels/transactionFilterDraft';
import { formatMonth, monthEnd, monthStart } from '../../viewmodels/transactionFormatting';

interface TransactionPeriodSheetProps {
  filter: TransactionFilterState;
  months: string[];
  onClose: () => void;
  onConfirm: (filter: TransactionFilterState) => void;
}

export function TransactionPeriodSheet({ filter, months, onClose, onConfirm }: TransactionPeriodSheetProps) {
  const [selected, setSelected] = useState(filter.fromDate && filter.toDate ? 'custom' : filter.month);
  const [fromDate, setFromDate] = useState(filter.fromDate ?? monthStart(filter.month).slice(0, 10));
  const [toDate, setToDate] = useState(filter.toDate ?? monthEnd(filter.month).slice(0, 10));
  const error = selected === 'custom' ? validatePeriod(fromDate, toDate) : undefined;
  const confirm = () => {
    if (error) {
      return;
    }
    onConfirm(selected === 'custom'
      ? { ...filter, fromDate: fromDate.trim(), toDate: toDate.trim() }
      : selectTransactionMonth(filter, selected));
  };

  return (
    <BottomSheet visible title="Choose a period" subtitle="Select an imported month or a custom range." onClose={onClose}
      footer={
        <View style={styles.actions}>
          <ActionButton label="Cancel" variant="secondary" onPress={onClose} style={styles.secondary} />
          <ActionButton label="Done" disabled={Boolean(error)} onPress={confirm} style={styles.primary} />
        </View>
      }>
      <View style={styles.customRange}>
        <SelectablePanel label="Custom range" description="Choose start and end dates" selected={selected === 'custom'} onPress={() => setSelected('custom')} />
        {selected === 'custom' ? (
          <View style={styles.fields}>
            <TextField label="Start date" placeholder="YYYY-MM-DD" autoCapitalize="none" value={fromDate} onChangeText={setFromDate} />
            <TextField label="End date" placeholder="YYYY-MM-DD" autoCapitalize="none" value={toDate} onChangeText={setToDate} error={error} />
          </View>
        ) : null}
      </View>
      {months.map((month) => (
        <SelectablePanel key={month} label={formatMonth(month)} selected={selected === month} onPress={() => setSelected(month)} />
      ))}
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.sm, paddingBottom: spacing.sm },
  secondary: { flex: 1 },
  primary: { flex: 2 },
  customRange: { gap: spacing.sm },
  fields: { gap: spacing.md, paddingHorizontal: spacing.sm },
});