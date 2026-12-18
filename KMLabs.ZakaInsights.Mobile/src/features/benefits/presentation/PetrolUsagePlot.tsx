import { useState } from 'react';
import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Line } from 'react-native-svg';
import { chartScale } from '../../../shared/charts/chartScale';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';

export interface PetrolUsagePoint {
  key: string;
  label: string;
  value: number | undefined;
  color: string;
}

interface PetrolUsagePlotProps {
  points: readonly PetrolUsagePoint[];
  formatTick: (value: number) => string;
  formatValue: (value: number) => string;
  showAxis?: boolean;
}

export function PetrolUsagePlot({ points, formatTick, formatValue, showAxis = false }: PetrolUsagePlotProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const [available, setAvailable] = useState(0);
  if (!points.some(({ value }) => value !== undefined)) {
    return <Text style={[typography.body, { color: colors.muted }]}>No readings were reported.</Text>;
  }
  const scale = chartScale(points.map(({ value }) => value));
  const ticks = scale.ticks.map((value) => ({ value, label: formatTick(value) }));
  const axisWidth = showAxis ? Math.min(120, Math.max(...ticks.map(({ label }) => label.length)) * 7 * fontScale + spacing.sm) : 0;
  const titleSpace = Math.max(22, 19 * fontScale);
  const barHeight = showAxis ? 142 : 92;
  const baseline = titleSpace + barHeight;
  const y = (value: number) => titleSpace + barHeight * scale.fraction(value);
  const step = Math.max((available - axisWidth) / points.length, (showAxis ? 80 : 48) * fontScale);
  const plotWidth = step * points.length;

  return <View onLayout={(event) => setAvailable(event.nativeEvent.layout.width)} style={styles.row}
    accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
    {showAxis ? <View style={{ width: axisWidth, height: baseline }}>
      {ticks.map(({ value, label }) => <Text key={value} numberOfLines={1} adjustsFontSizeToFit
        style={[typography.caption, styles.tick, { top: y(value) - titleSpace / 2, height: titleSpace, color: colors.muted }]}>{label}</Text>)}
    </View> : null}
    <ScrollView horizontal scrollEnabled={available > 0 && plotWidth > available - axisWidth + 1}
      showsHorizontalScrollIndicator={available > 0 && plotWidth > available - axisWidth + 1} style={styles.scroll}>
      <View style={{ width: plotWidth }}>
        <View style={StyleSheet.absoluteFill} pointerEvents="none">
          <Svg width={plotWidth} height={baseline + 1}>
            {ticks.map(({ value }) => <Line key={value} x1={0} x2={plotWidth} y1={y(value)} y2={y(value)}
              stroke={value === 0 ? colors.muted : colors.softBorder} strokeDasharray={value === 0 ? undefined : '3 3'} />)}
          </Svg>
        </View>
        <View style={styles.row}>
          {points.map(({ key, label, value, color }) => {
            const height = value === undefined ? 0 : Math.max(2, baseline - y(value));
            return <View key={key} style={{ width: step }}>
              <View style={[styles.barSlot, { height: baseline }]}>
                {value !== undefined ? <View style={[styles.bar, { height, width: Math.min(50, step * 0.62), backgroundColor: color }]} /> : null}
                <Text numberOfLines={1} adjustsFontSizeToFit style={[typography.compactLabel, styles.barValue,
                  { bottom: height + spacing.xs, color: value === undefined ? colors.muted : colors.text }]}>
                  {value === undefined ? '—' : formatValue(value)}
                </Text>
              </View>
              <Text style={[typography.caption, styles.label, { color: colors.muted }]}>{label}</Text>
            </View>;
          })}
        </View>
      </View>
    </ScrollView>
  </View>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row' },
  scroll: { flex: 1, minWidth: 0 },
  tick: { position: 'absolute', left: 0, right: spacing.xs, textAlign: 'right', textAlignVertical: 'center' },
  barSlot: { alignItems: 'center', justifyContent: 'flex-end' },
  bar: { borderTopLeftRadius: radius.sm, borderTopRightRadius: radius.sm },
  barValue: { position: 'absolute', left: 0, right: 0, textAlign: 'center', fontVariant: ['tabular-nums'] },
  label: { textAlign: 'center', paddingHorizontal: spacing.xs, paddingTop: spacing.sm, paddingBottom: spacing.xs },
});
