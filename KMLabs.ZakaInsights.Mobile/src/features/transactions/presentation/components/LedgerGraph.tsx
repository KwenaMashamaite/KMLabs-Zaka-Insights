import { ScrollView, StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import Svg, { Circle, Line, Polyline, Rect } from 'react-native-svg';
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
  line?: boolean;
  note?: string;
}

export function LedgerGraph({ title, points, valueLabel, pointLabel, seriesLabels, line, note }: LedgerGraphProps) {
  const { colors } = useAppTheme();
  const { width } = useWindowDimensions();
  const allValues = points.flatMap(({ values }) => values);
  const low = allValues.reduce((current, next) => Math.min(current, next), 0);
  const high = allValues.reduce((current, next) => Math.max(current, next), 0);
  const height = 148;
  const plotWidth = Math.max(Math.min(width - 76, 520), 145, points.length * 50);
  const step = plotWidth / points.length;
  const y = (value: number) => 10 + (high - value) / (high - low || 1) * (height - 20);
  const palette = [colors.positive, colors.informationText];
  const styleFor = (index: number) => palette[index] ?? colors.text;

  return (
    <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      {note ? <Text style={[typography.caption, { color: colors.muted }]}>{note}</Text> : null}
      <View style={styles.row}>
        {(low === high ? [0] : [low, high]).map((tick) =>
          <Text key={tick} style={[typography.caption, { color: colors.muted }]}>{valueLabel(tick)}</Text>)}
      </View>
      <ScrollView horizontal>
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <Svg width={plotWidth} height={height}>
            <Line x1={0} x2={plotWidth} y1={y(0)} y2={y(0)} stroke={colors.border} />
            {line ? <>
              <Polyline points={points.map((point, index) => [step * (index + 0.5), y(point.values[0])].join(',')).join(' ')}
                stroke={colors.positive} strokeWidth={2} fill="none" />
              {points.map((point, index) => <Circle key={point.label} cx={step * (index + 0.5)} cy={y(point.values[0])} r={2.5} fill={colors.positive} />)}
            </> : points.flatMap((point, index) => {
              const bar = Math.min(21, step * 0.66 / point.values.length);
              return point.values.map((value, series) => <Rect key={point.label + ':' + series}
                x={step * (index + 0.5) + (series - point.values.length / 2) * bar} y={Math.min(y(0), y(value))}
                width={Math.max(1, bar - 2)} height={Math.abs(y(0) - y(value))} fill={styleFor(series)} />);
            })}
          </Svg>
          <View style={styles.axis}>{points.map(({ label }) => (
            <Text key={label} numberOfLines={1} style={[typography.caption, { width: step, color: colors.muted, textAlign: 'center' }]}>{pointLabel(label)}</Text>
          ))}</View>
        </View>
      </ScrollView>
      {seriesLabels ? <View style={styles.row}>{seriesLabels.map((label, index) => <Text key={label}
        style={[typography.caption, { color: styleFor(index) }]}>{label}</Text>)}</View> : null}
      {points.map(({ label, values }) => <View key={label} style={[styles.row, styles.value, { borderColor: colors.softBorder }]}>
        <Text style={[typography.body, { color: colors.text }]}>{pointLabel(label)}</Text>
        <Text style={[typography.body, { color: colors.text }]}>{values.map((value, index) => seriesLabels
          ? seriesLabels[index] + ' ' + valueLabel(value) : valueLabel(value)).join(' · ')}</Text>
      </View>)}
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
  axis: { flexDirection: 'row' }, value: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
});
