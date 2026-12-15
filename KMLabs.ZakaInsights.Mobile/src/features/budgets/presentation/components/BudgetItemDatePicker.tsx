import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetItemDatePickerProps {
  value: string;
  start: string;
  end: string;
  onClose: () => void;
  onSelect: (value: string) => void;
}

export function BudgetItemDatePicker({ value, start, end, onClose, onSelect }: BudgetItemDatePickerProps) {
  const { colors } = useAppTheme();
  const from = start.slice(0, 10);
  const until = end.slice(0, 10);
  const [month, setMonth] = useState((value >= from && value <= until ? value : from).slice(0, 7));
  const [draft, setDraft] = useState(value >= from && value <= until ? value : '');
  const date = new Date(`${month}-01T00:00:00Z`);
  const days = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 0)).getUTCDate();
  const offset = (date.getUTCDay() + 6) % 7;
  const step = (delta: number) => {
    const next = new Date(date);
    next.setUTCMonth(date.getUTCMonth() + delta);
    setMonth(next.toISOString().slice(0, 7));
  };

  return (
    <BottomSheet visible title="Choose a date" onClose={onClose}
      footer={<View style={styles.actions}>
        <ActionButton label="Cancel" variant="secondary" onPress={onClose} />
        <ActionButton label="Use date" disabled={!draft} onPress={() => { onSelect(draft); onClose(); }} />
      </View>}>
      <View style={styles.actions}>
        <ActionButton label="‹" accessibilityLabel="Previous month" variant="secondary" disabled={month <= from.slice(0, 7)} onPress={() => step(-1)} />
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
          {date.toLocaleDateString('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' })}
        </Text>
        <ActionButton label="›" accessibilityLabel="Next month" variant="secondary" disabled={month >= until.slice(0, 7)} onPress={() => step(1)} />
      </View>
      <View style={styles.grid}>
        {['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map((day) => (
          <Text key={day} style={[typography.caption, styles.cell, { color: colors.muted, textAlign: 'center' }]}>{day}</Text>
        ))}
        {Array.from({ length: offset }, (_, index) => <View key={`blank:${index}`} style={styles.cell} />)}
        {Array.from({ length: days }, (_, index) => {
          const key = `${month}-${String(index + 1).padStart(2, '0')}`;
          return <ActionButton key={key} style={styles.cell} label={String(index + 1)} accessibilityLabel={`${key}${draft === key ? ', selected' : ''}`}
            disabled={key < from || key > until} variant={draft === key ? 'primary' : 'text'} onPress={() => setDraft(key)} />;
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  actions: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
  grid: { flexDirection: 'row', flexWrap: 'wrap', rowGap: spacing.xs, marginTop: spacing.md },
  cell: { width: '14.28%', paddingHorizontal: 0, minWidth: 0 },
});
