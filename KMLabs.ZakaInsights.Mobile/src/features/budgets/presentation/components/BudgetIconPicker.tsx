import { useMemo, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetIconOption } from '../../models/BudgetIconOption';
import { findBudgetIcon, searchBudgetIcons } from '../../viewmodels/budgetIconCatalog';
import { BudgetItemIcon } from './BudgetItemIcon';

export function BudgetIconPicker({ selected, onSelect, onClose }: {
  selected: string;
  onSelect: (key: string) => void;
  onClose: () => void;
}) {
  const { colors } = useAppTheme();
  const [query, setQuery] = useState('');
  const [draft, setDraft] = useState(selected);
  const draftOption = findBudgetIcon(draft);
  const groups = useMemo(() => {
    const byGroup = new Map<string, BudgetIconOption[]>();
    for (const option of searchBudgetIcons(query)) {
      const entries = byGroup.get(option.group) ?? [];
      entries.push(option);
      byGroup.set(option.group, entries);
    }
    return [...byGroup];
  }, [query]);

  return <BottomSheet visible title="Choose an icon" onClose={onClose}
    footer={<SheetActionFooter>
      <ActionButton label="Cancel" variant="secondary" onPress={onClose} />
      <ActionButton label="Done" onPress={() => { onSelect(draft); onClose(); }} />
    </SheetActionFooter>}>
    <View style={styles.groups}>
      <SearchField placeholder="Search budget icons" accessibilityLabel="Search budget icons" value={query} onChangeText={setQuery} />
      {!draftOption && !query.trim() ? (
        <View style={styles.current}>
          <BudgetItemIcon icon={draft} size={40} />
          <Text style={[typography.body, styles.label, { color: colors.muted }]}>
            Your saved icon uses the general budget illustration. Choose another icon to replace it.
          </Text>
        </View>
      ) : null}
      {groups.length ? groups.map(([group, options]) => (
        <View key={group} style={styles.group}>
          <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>{group}</Text>
          {options.map(({ key, label }) => {
            const checked = draftOption?.key === key;
            return <Pressable key={key} accessibilityRole="radio" accessibilityLabel={label}
              accessibilityState={{ checked }} onPress={() => setDraft(key)}
              style={({ pressed }) => [styles.option, {
                backgroundColor: checked || pressed ? colors.surfaceRaised : colors.surface,
                borderColor: checked ? colors.border : colors.softBorder,
              }]}>
              <BudgetItemIcon icon={key} />
              <Text style={[typography.body, styles.label, { color: colors.text }]}>{label}</Text>
              <SelectionMark selected={checked} />
            </Pressable>;
          })}
        </View>
      )) : <Text style={[typography.body, { color: colors.muted }]}>No matching icons.</Text>}
    </View>
  </BottomSheet>;
}

const styles = StyleSheet.create({
  groups: { gap: spacing.md },
  group: { gap: spacing.xs },
  current: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  option: {
    minHeight: 56, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, padding: spacing.xs,
    borderWidth: 1, borderRadius: radius.md,
  },
  label: { flex: 1, minWidth: 0 },
});
