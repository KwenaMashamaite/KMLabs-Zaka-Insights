import { Fragment } from 'react';
import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetMetric {
  label: string;
  value: string;
  emphasis?: string;
  weight?: number;
}

export function BudgetCardMetrics({ metrics }: { metrics: BudgetMetric[] }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 340 || fontScale > 1.2;

  return (
    <View style={[styles.metrics, stacked && styles.stacked]}>
      {metrics.map(({ label, value, emphasis, weight = 1 }, index) => (
        <Fragment key={label}>
          {index > 0 ? <View style={[stacked ? styles.horizontalDivider : styles.verticalDivider, { backgroundColor: colors.softBorder }]} /> : null}
          <View style={[styles.metric, !stacked && { flex: weight }]}>
            <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
            <Text style={[metrics.length === 2 ? typography.sectionTitle : typography.contentHeading, styles.value, { color: emphasis ?? colors.text }]}>{value}</Text>
          </View>
        </Fragment>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  metrics: { flexDirection: 'row', gap: spacing.md },
  stacked: { flexDirection: 'column', gap: spacing.sm },
  metric: { minWidth: 0, gap: spacing.xs },
  value: { fontVariant: ['tabular-nums'] },
  verticalDivider: { width: StyleSheet.hairlineWidth },
  horizontalDivider: { height: StyleSheet.hairlineWidth },
});
