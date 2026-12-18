import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import type { splitBalance } from '../../viewmodels/transactionSplitDraft';

export function SplitAllocationStatus({ balance }: { balance: ReturnType<typeof splitBalance> }) {
  const { colors } = useAppTheme();
  const balanced = balance.remainingCents === 0;
  const status = balanced ? 'Balanced'
    : balance.remainingCents > 0 ? formatMoney(balance.remainingCents / 100) + ' left to allocate'
      : formatMoney(-balance.remainingCents / 100) + ' over the original amount';
  const color = balanced ? colors.positive : balance.remainingCents < 0 ? colors.error : colors.informationText;

  return (
    <View style={[styles.row, { borderColor: colors.softBorder }]} accessibilityLiveRegion="polite">
      <Text style={[typography.caption, { color: colors.muted }]}>Allocated</Text>
      <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(balance.allocatedCents / 100)} of {formatMoney(balance.parentCents / 100)}</Text>
      <View style={styles.status}>
        {balanced ? <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <ControlIcon name="check" size={16} color={color} />
        </View> : null}
        <Text style={[typography.compactLabel, styles.statusText, { color }]}>{status}</Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between',
    columnGap: spacing.sm, rowGap: spacing.xs, borderBottomWidth: StyleSheet.hairlineWidth, paddingBottom: spacing.sm },
  amount: { ...typography.compactLabel, flexShrink: 1, fontVariant: ['tabular-nums'] },
  status: { marginLeft: 'auto', flexDirection: 'row', alignItems: 'center', flexShrink: 1, gap: spacing.xs },
  statusText: { flexShrink: 1, textAlign: 'right' },
});
