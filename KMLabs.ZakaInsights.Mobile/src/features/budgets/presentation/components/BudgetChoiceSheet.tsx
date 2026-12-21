import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetChoiceSheetProps<T extends string | number> {
  labelFor: (value: T) => string;
  onClose: () => void;
  onSelect: (value: T) => void;
  options: T[];
  selected: T | null;
  title: string;
  searchable?: boolean;
  searchPlaceholder?: string;
  confirmLabel?: string;
  renderLeading?: (option: T) => ReactNode;
}

export function BudgetChoiceSheet<T extends string | number>({ labelFor, onClose, onSelect, options, selected, title, searchable, searchPlaceholder = 'Search options', confirmLabel = 'Done', renderLeading }: BudgetChoiceSheetProps<T>) {
  const { colors } = useAppTheme();
  const [query, setQuery] = useState('');
  const [draft, setDraft] = useState(selected);
  const matches = options.filter((option) => labelFor(option).toLowerCase().includes(query.trim().toLowerCase()));

  return (
    <BottomSheet visible title={title} onClose={onClose}
      footer={<SheetActionFooter>
        <ActionButton label={confirmLabel} disabled={draft === null}
          onPress={() => { if (draft !== null) { onSelect(draft); onClose(); } }} />
      </SheetActionFooter>}>
      <View style={{ gap: spacing.sm }}>
        {searchable ? <SearchField placeholder={searchPlaceholder} value={query} onChangeText={setQuery} /> : null}
        {matches.length ? matches.map((value) => renderLeading ? (
          <Pressable key={value} accessibilityRole="radio" accessibilityLabel={labelFor(value)} accessibilityState={{ checked: draft === value }}
            onPress={() => setDraft(value)} style={({ pressed }) => pressed && styles.pressed}>
            <Panel variant={draft === value ? 'selected' : 'default'} style={[styles.radio, draft === value && {
              backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border,
            }]}>
              {renderLeading(value)}
              <Text style={[typography.segment, styles.label, { color: colors.text }]}>{labelFor(value)}</Text>
              <SelectionMark selected={draft === value} />
            </Panel>
          </Pressable>
        ) : (
          <SelectablePanel key={value} label={labelFor(value)} selected={draft === value}
            onPress={() => setDraft(value)} />
        )) : <Text style={[typography.body, { color: colors.muted }]}>{query.trim() ? 'No matching options.' : 'No options available.'}</Text>}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  radio: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48, paddingVertical: spacing.sm },
  label: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
