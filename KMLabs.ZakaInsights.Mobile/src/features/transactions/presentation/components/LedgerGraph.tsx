import { Text } from 'react-native';
import { CartesianChart } from '../../../../shared/charts/CartesianChart';
import { datePosition } from '../../../../shared/charts/chartScale';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { LedgerGraphPoint } from '../../viewmodels/ledgerGraphSeries';

interface LedgerGraphProps {
  title: string;
  points: LedgerGraphPoint[];
  valueLabel: (value: number) => string;
  pointLabel: (value: string) => string;
  seriesLabels?: string[];
  interval?: 'day' | 'month';
  count?: boolean;
  line?: boolean;
  note?: string;
}

export function LedgerGraph({ title, points, valueLabel, pointLabel, seriesLabels, interval, count, line, note }: LedgerGraphProps) {
  const { colors } = useAppTheme();
  const palette = [colors.positive, colors.informationText];

  return (
    <Panel style={{ gap: spacing.md }}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      {note ? <Text style={[typography.caption, { color: colors.muted }]}>{note}</Text> : null}
      <CartesianChart
        points={points.map(({ label, values }, index) => ({ key: label + ':' + index, label: pointLabel(label),
          detailLabel: interval === 'day' ? label : pointLabel(label),
          position: interval ? datePosition(label, interval) : undefined, values }))}
        series={(seriesLabels ?? [title]).map((label, index) => ({
          label, color: palette[index] ?? colors.text, kind: line ? 'line' : 'bar',
        }))}
        unitLabel={count ? 'Transactions' : 'Amount (ZAR)'} integer={count} formatValue={valueLabel} />
    </Panel>
  );
}
