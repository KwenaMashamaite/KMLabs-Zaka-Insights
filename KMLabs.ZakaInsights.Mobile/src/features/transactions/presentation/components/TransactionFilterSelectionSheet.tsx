import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { toggleMultipleSelection } from '../../viewmodels/transactionFilterDraft';
import { FilterChoiceRow } from './FilterChoiceRow';

const accountSections = ['Transaction', 'Credit', 'Savings'] as const;

export interface TransactionFilterOption {
  value: string;
  label: string;
  description?: string;
  provider?: string;
  group?: string;
  accountSection?: typeof accountSections[number];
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
  const { colors } = useAppTheme();
  const [pending, setPending] = useState(() => [...selected]);
  const [search, setSearch] = useState('');
  const query = search.trim().toLowerCase();
  const visible = options.filter((option) => [option.label, option.description, option.group, option.accountSection,
    option.group && bankProviderPresentation(option.group).label].filter(Boolean).join(' ').toLowerCase().includes(query));
  const groups = Array.from(new Set(visible.map((option) => option.group)));
  const row = (option: TransactionFilterOption) => <FilterChoiceRow key={option.value} label={option.label}
    description={option.description} leading={option.provider ? <BankProviderIcon provider={option.provider} size={30} /> : undefined}
    multiple selected={pending.includes(option.value)} onPress={() => setPending((values) => toggleMultipleSelection(values, option.value))} />;

  return (
    <BottomSheet visible title={title} subtitle={subtitle} onClose={onClose}
      footer={<SheetActionFooter><ActionButton label="Apply" onPress={() => onConfirm(pending)} /></SheetActionFooter>}>
      {searchable ? <SearchField accessibilityLabel="Search accounts" placeholder="Search accounts" value={search} onChangeText={setSearch} /> : null}
      {!query ? <FilterChoiceRow label={allLabel} multiple selected={pending.length === 0} onPress={() => setPending([])} /> : null}
      {groups.map((group) => {
        const choices = visible.filter((option) => option.group === group);
        return <View key={group ?? 'options'} style={styles.group}>
          {group ? <View style={styles.heading}>
            <BankProviderIcon provider={group} size={24} />
            <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted, flex: 1 }]}>{bankProviderPresentation(group).label}</Text>
          </View> : null}
          {accountSections.map((section) => {
            const accounts = choices.filter((option) => option.accountSection === section);
            return accounts.length ? (
              <View key={section} style={styles.group}>
                <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>{section}</Text>
                {accounts.map(row)}
              </View>
            ) : null;
          })}
          {choices.filter((option) => !option.accountSection).map(row)}
        </View>;
      })}
      {visible.length === 0 && query ? <Text style={[typography.caption, { color: colors.muted, paddingVertical: spacing.md }]}>No matching accounts</Text> : null}
      {options.length === 0 && !query ? <Text style={[typography.caption, { color: colors.muted }]}>No available choices</Text> : null}
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  group: { gap: spacing.sm },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
});
