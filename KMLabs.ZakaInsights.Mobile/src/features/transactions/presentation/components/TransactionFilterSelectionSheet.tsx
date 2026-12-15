import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { toggleMultipleSelection } from '../../viewmodels/transactionFilterDraft';

export interface TransactionFilterOption {
  value: string;
  label: string;
  description?: string;
}

interface TransactionFilterSelectionSheetProps {
  title: string;
  subtitle: string;
  options: TransactionFilterOption[];
  selected: string[];
  allLabel: string;
  searchable?: boolean;
  onClose: () => void;
  onConfirm: (values: string[]) => void;
}

export function TransactionFilterSelectionSheet({
  title, subtitle, options, selected, allLabel, searchable = false, onClose, onConfirm,
}: TransactionFilterSelectionSheetProps) {
  const [pending, setPending] = useState(() => [...selected]);
  const [search, setSearch] = useState('');
  const query = search.trim().toLowerCase();
  const visible = options.filter((option) => (option.label + ' ' + (option.description ?? '')).toLowerCase().includes(query));

  return (
    <BottomSheet visible title={title} subtitle={subtitle} onClose={onClose}
      footer={
        <View style={styles.actions}>
          <ActionButton label="Cancel" variant="secondary" onPress={onClose} style={styles.secondary} />
          <ActionButton label="Done" onPress={() => onConfirm(pending)} style={styles.primary} />
        </View>
      }>
      {searchable ? <SearchField accessibilityLabel="Search accounts" placeholder="Search accounts" value={search} onChangeText={setSearch} /> : null}
      {!query ? <SelectablePanel label={allLabel} multiple selected={pending.length === 0} onPress={() => setPending([])} /> : null}
      {visible.map((option) => (
        <SelectablePanel key={option.value} label={option.label} description={option.description}
          multiple selected={pending.includes(option.value)}
          onPress={() => setPending((values) => toggleMultipleSelection(values, option.value))} />
      ))}
      {visible.length === 0 && query ? <EmptyOptions /> : null}
    </BottomSheet>
  );
}

function EmptyOptions() {
  const { colors } = useAppTheme();
  return <Text style={[styles.empty, { color: colors.muted }]}>No matching accounts</Text>;
}
const styles = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.sm, paddingBottom: spacing.sm },
  secondary: { flex: 1 },
  primary: { flex: 2 },
  empty: { ...typography.caption, paddingVertical: spacing.md },
});