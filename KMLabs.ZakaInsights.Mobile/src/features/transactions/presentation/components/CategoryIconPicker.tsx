import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { SearchField } from '../../../../shared/components/SearchField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { findCustomCategoryIcon, searchCustomCategoryIcons } from '../../viewmodels/customCategoryIconCatalog';
import { GroupingChoiceRow, GroupingHint } from './GroupingCategoryFields';

interface Props {
  value: string | null;
  allowClear?: boolean;
  requireChange?: boolean;
  busy?: boolean;
  error?: string;
  onClose: () => void;
  onApply: (icon: string | null) => void;
}

/** Bank and custom categories share this catalogue and the same radio-selection sheet. */
export function CategoryIconPicker({ value, allowClear = false, requireChange = false, busy = false, error, onClose, onApply }: Props) {
  const { colors } = useAppTheme();
  const [pending, setPending] = useState(value);
  const [search, setSearch] = useState('');
  const visible = searchCustomCategoryIcons(search);
  const groups = [...new Set(visible.map((option) => option.group))];
  const valid = pending === null ? allowClear : Boolean(findCustomCategoryIcon(pending));
  const showDefault = allowClear && (!search.trim() || 'default no assigned icon'.includes(search.trim().toLowerCase()));
  return <BottomSheet visible title="Category icon" dismissible={!busy} onClose={onClose}
    footer={<SheetConfirmationAction confirmLabel="Apply" busy={busy}
      confirmDisabled={!valid || (requireChange && pending === value)} onConfirm={() => { if (valid && !busy) onApply(pending); }} />}>
    <View style={styles.stack}>
      {allowClear ? <GroupingHint>Choose an icon for this bank category, or use the default. Imported transactions and category names stay unchanged.</GroupingHint> : null}
      <SearchField placeholder="Search icons" value={search} onChangeText={setSearch} disabled={busy} />
      {showDefault ? <GroupingChoiceRow option={{ value: '', label: 'Default icon', hint: 'No assigned icon', icon: 'category' }}
        selected={pending === null} disabled={busy} onPress={() => setPending(null)} /> : null}
      {groups.map((group) => <View key={group} style={styles.stack}>
        <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted, fontWeight: '700' }]}>{group}</Text>
        {visible.filter((option) => option.group === group).map((option) => <GroupingChoiceRow key={option.key}
          option={{ value: option.key, label: option.label, icon: option.key }} selected={pending === option.key}
          disabled={busy} onPress={() => setPending(option.key)} />)}
      </View>)}
      {!visible.length && !showDefault ? <Text style={[typography.body, { color: colors.muted }]}>No matching icons.</Text> : null}
      {error ? <FeedbackNotice title={error} compact /> : null}
    </View>
  </BottomSheet>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
