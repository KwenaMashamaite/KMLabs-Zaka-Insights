import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { spacing } from '../../../../theme/layoutTokens';
import type { FutureOverrideSort } from '../../viewmodels/futureOverrideRules';

const fields = [
  { value: 'date', label: 'Date created', description: undefined },
  { value: 'bank', label: 'Bank', description: undefined },
  { value: 'description', label: 'Description', description: undefined },
  { value: 'category', label: 'Category', description: 'Original category, then new category' },
] as const;

interface FutureOverrideSortSheetProps {
  sort: FutureOverrideSort;
  onClose: () => void;
  onApply: (sort: FutureOverrideSort) => void;
}

export function FutureOverrideSortSheet({ sort, onClose, onApply }: FutureOverrideSortSheetProps) {
  const [pending, setPending] = useState(sort);
  return (
    <ConfirmationSheet visible title="Sort rules" confirmLabel="Apply sort" onCancel={onClose} onConfirm={() => onApply(pending)}>
      <View style={styles.stack}>
        {fields.map((field) => (
          <SelectablePanel key={field.value} label={field.label} description={field.description} selected={pending.field === field.value}
            onPress={() => setPending((current) => current.field === field.value ? current
              : { field: field.value, direction: field.value === 'date' ? 'desc' : 'asc' })} />
        ))}
        <SegmentedTabs label="Sort direction" value={pending.direction}
          options={pending.field === 'date' ? [{ value: 'desc', label: 'Newest first' }, { value: 'asc', label: 'Oldest first' }]
            : [{ value: 'asc', label: 'A to Z' }, { value: 'desc', label: 'Z to A' }]}
          onChange={(direction) => setPending((current) => ({ ...current, direction }))} />
      </View>
    </ConfirmationSheet>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
