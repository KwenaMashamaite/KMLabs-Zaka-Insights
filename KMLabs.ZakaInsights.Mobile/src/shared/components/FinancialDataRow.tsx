import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

export function FinancialDataRow({ label, value, emphasized = false, separator = true }: {
  label: string; value: string; emphasized?: boolean; separator?: boolean;
}) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width / fontScale < 265;
  return <View style={[styles.row, stacked && styles.stacked,
    separator && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
    <Text style={[typography.body, !stacked && styles.label, { color: colors.muted }]}>{label}</Text>
    <Text style={[emphasized ? typography.contentHeading : typography.body, styles.value,
      !stacked && { maxWidth: '55%' }, { color: colors.text }]}>{value}</Text>
  </View>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.sm, paddingVertical: spacing.sm },
  stacked: { flexDirection: 'column', alignItems: 'stretch', gap: spacing.xs },
  label: { flex: 1, minWidth: 0 },
  value: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
});
