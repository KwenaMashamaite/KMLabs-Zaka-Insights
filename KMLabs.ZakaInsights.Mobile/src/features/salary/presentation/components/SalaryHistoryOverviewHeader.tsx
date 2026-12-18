import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { SalaryHistoryPoint } from '../../models/SalaryHistoryPoint';
import { latestSalaryChange, salaryMonthLabel } from '../../viewmodels/salaryHistoryOverview';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

export function SalaryHistoryOverviewFilters({ period, provider, metric, onOpen }:
  { period: string; provider: string; metric: string; onOpen: () => void }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.filters}>
      <View style={styles.copy}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{period}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{provider} · {metric}</Text>
      </View>
      <ActionButton label="Filters" icon="filter" variant="secondary" onPress={onOpen} />
    </View>
  );
}

export function SalaryLatestPay({ observed }: { observed: SalaryHistoryPoint[] }) {
  const { colors } = useAppTheme();
  const change = latestSalaryChange(observed);
  if (!change) return null;
  const { latest, previous, delta } = change;
  const comparison = previous && delta !== undefined
    ? `${delta === 0 ? 'Unchanged' : `${delta > 0 ? 'Up' : 'Down'} ${formatCurrency(Math.abs(delta))}`} from ${salaryMonthLabel(previous.month, true, previous.month.slice(0, 4) !== latest.month.slice(0, 4))}`
    : null;

  return (
    <Panel style={styles.card}>
      <View style={styles.title}>
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.shrink, { color: colors.informationText }]}>Take-home pay</Text>
        <Text style={[typography.body, styles.month, { color: colors.muted }]}>{salaryMonthLabel(latest.month, true, true)}</Text>
      </View>
      <View style={styles.hero}>
        <View style={styles.copy}>
          <Text style={[typography.display, styles.amount, { color: colors.text }]}>{formatCurrency(latest.nett)}</Text>
          {comparison ? <Text style={[typography.body, { color: colors.muted }]}>{comparison}</Text> : null}
        </View>
        <AppArtwork name="wallet" size={50} />
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  filters: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.md },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: '56%', minWidth: 0, gap: spacing.xs },
  card: { gap: spacing.sm },
  title: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'baseline', gap: spacing.xs },
  shrink: { flexShrink: 1 },
  month: { flexShrink: 1, textAlign: 'right' },
  hero: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  amount: { fontVariant: ['tabular-nums'] },
});
