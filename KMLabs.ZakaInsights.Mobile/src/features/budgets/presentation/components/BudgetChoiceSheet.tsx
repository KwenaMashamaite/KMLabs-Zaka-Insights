import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState } from 'react';
import { Text, View } from 'react-native';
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
}

export function BudgetChoiceSheet<T extends string | number>({ labelFor, onClose, onSelect, options, selected, title, searchable }: BudgetChoiceSheetProps<T>) {
  const { colors } = useAppTheme();
  const [query, setQuery] = useState('');
  const [draft, setDraft] = useState(selected);
  const matches = options.filter((option) => labelFor(option).toLowerCase().includes(query.trim().toLowerCase()));

  return (
    <BottomSheet visible title={title} onClose={onClose}
      footer={<SheetActionFooter>
        <ActionButton label="Cancel" variant="secondary" onPress={onClose} />
        <ActionButton label="Done" disabled={draft === null}
          onPress={() => { if (draft !== null) { onSelect(draft); onClose(); } }} />
      </SheetActionFooter>}>
      <View style={{ gap: spacing.sm }}>
        {searchable ? <SearchField placeholder="Search options" value={query} onChangeText={setQuery} /> : null}
        {matches.length ? matches.map((value) => (
          <SelectablePanel key={value} label={labelFor(value)} selected={draft === value}
            onPress={() => setDraft(value)} />
        )) : <Text style={[typography.body, { color: colors.muted }]}>{query.trim() ? 'No matching options.' : 'No options available.'}</Text>}
      </View>
    </BottomSheet>
  );
}
