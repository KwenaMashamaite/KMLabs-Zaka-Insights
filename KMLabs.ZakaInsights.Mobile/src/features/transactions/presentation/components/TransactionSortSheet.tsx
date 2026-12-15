import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { spacing } from '../../../../theme/layoutTokens';
import type { TransactionSort } from '../../models/TransactionApiTypes';

const fields: Array<{ value: TransactionSort['sortBy']; label: string }> = [
  { value: 1, label: 'Date' }, { value: 2, label: 'Description' }, { value: 8, label: 'Amount' },
  { value: 3, label: 'Category' }, { value: 4, label: 'Money in' }, { value: 5, label: 'Money out' },
  { value: 6, label: 'Fees' }, { value: 7, label: 'Balance' }, { value: 9, label: 'Flow' },
];

interface TransactionSortSheetProps {
  sort: TransactionSort;
  singleAccount: boolean;
  onClose: () => void;
  onConfirm: (sort: TransactionSort) => void;
}

export function TransactionSortSheet({ sort, singleAccount, onClose, onConfirm }: TransactionSortSheetProps) {
  const [pending, setPending] = useState(() => ({ ...sort }));
  return (
    <BottomSheet visible title="Sort transactions" subtitle="Choose a field and direction." onClose={onClose}
      footer={
        <View style={styles.actions}>
          <ActionButton label="Cancel" variant="secondary" onPress={onClose} style={styles.secondary} />
          <ActionButton label="Apply sort" disabled={pending.sortBy === 7 && !singleAccount}
            onPress={() => onConfirm(pending)} style={styles.primary} />
        </View>
      }>
      <SegmentedTabs label="Sort direction" options={[{ value: '2', label: 'Descending' }, { value: '1', label: 'Ascending' }]}
        value={String(pending.direction)} onChange={(value) => setPending({ ...pending, direction: value === '1' ? 1 : 2 })} />
      <View style={styles.fields}>
        {fields.map((field) => (
          <ActionButton key={field.value} label={field.label} variant={pending.sortBy === field.value ? 'primary' : 'secondary'}
            disabled={field.value === 7 && !singleAccount} onPress={() => setPending({ ...pending, sortBy: field.value })} style={styles.field} />
        ))}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.sm, paddingBottom: spacing.sm },
  secondary: { flex: 1 },
  primary: { flex: 2 },
  fields: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, marginTop: spacing.md },
  field: { width: '48%' },
});