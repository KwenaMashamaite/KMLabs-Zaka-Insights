import { StyleSheet, Text, View } from 'react-native';
import { ChartTrack, ChartTrackScale } from '../../../../shared/charts/ChartTrack';
import { CompositionRing } from '../../../../shared/charts/CompositionRing';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { formatMoney } from '../../viewmodels/transactionFormatting';

interface CategoryBreakdownItem {
  name: string;
  amount: number;
  percentage: number;
}

export function DerivedCategoryBreakdownChart({ items, mode }: { items: CategoryBreakdownItem[]; mode: 'bars' | 'pie' }) {
  const { colors } = useAppTheme();
  const palette = [colors.informationText, colors.positive, colors.muted, colors.quiet, colors.text];
  const percentage = (fraction: number) => (100 * fraction).toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';

  return (
    <View style={styles.stack}>
      {mode === 'pie' ? <Panel style={styles.barCard}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Share of plotted amounts</Text>
        <CompositionRing slices={items.map((item, index) => ({ key: item.name, label: item.name, fraction: item.percentage,
          color: palette[index % palette.length], value: formatMoney(item.amount) + ' · ' + percentage(item.percentage) }))} />
      </Panel> : <ChartTrackScale maximum={1} formatValue={percentage} />}
      {items.filter((item) => mode === 'bars' || item.percentage <= 0).map((item) => (
        <Panel key={item.name} style={styles.barCard}>
          <View style={styles.barHeading}>
            <Text style={[styles.name, { color: colors.text }]}>{item.name}</Text>
            <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
          </View>
          {mode === 'bars' ? <>
            <ChartTrack color={colors.informationText} percent={item.percentage * 100} />
            <Text style={[typography.caption, { color: colors.muted }]}>{percentage(item.percentage)} of plotted amounts</Text>
          </> : null}
        </Panel>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  barCard: { gap: spacing.sm },
  barHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.sm },
  name: { ...typography.body, flexGrow: 1, flexShrink: 1, fontWeight: '700' },
  amount: { ...typography.body, fontWeight: '800' },
});
