import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

export function TransactionFilterGroupRow({ label, value, icon, onPress, disabled = false, separator = false, expanded, highlightValue = false }: {
  label: string; value?: string; icon: ReactNode; onPress: () => void; disabled?: boolean; separator?: boolean; expanded?: boolean; highlightValue?: boolean;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" accessibilityLabel={[label, value].filter(Boolean).join(', ')}
    accessibilityState={{ disabled, ...(expanded === undefined ? {} : { expanded }) }} disabled={disabled}
    onPress={() => { interact(); onPress(); }} style={({ pressed }) => [styles.row, separator && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder },
      (disabled || pressed) && { opacity: disabled ? 0.5 : 0.75 }]}>
    {icon}
    <Text style={[typography.body, styles.label, { color: colors.text, fontWeight: '700' }]}>{label}</Text>
    {value ? <Text style={[typography.caption, styles.value, { color: highlightValue ? colors.informationText : colors.muted }]}>{value}</Text> : null}
    <View style={expanded ? { transform: [{ rotate: '180deg' }] } : undefined}>
      <ControlIcon name={expanded === undefined ? 'chevron-right' : 'chevron-down'} color={colors.muted} size={16} />
    </View>
  </Pressable>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', minHeight: 46, gap: spacing.sm, paddingVertical: spacing.sm },
  label: { flex: 1, minWidth: 0 }, value: { flexShrink: 1, maxWidth: '50%', textAlign: 'right' },
});
