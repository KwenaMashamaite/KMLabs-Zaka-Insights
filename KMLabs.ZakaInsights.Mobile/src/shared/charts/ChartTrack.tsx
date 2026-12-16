import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { safePercent } from './chartScale';

export function ChartTrack({ percent, color, marker }: { percent: number; color?: string; marker?: number }) {
  const { colors } = useAppTheme();
  return <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
    style={[styles.track, { backgroundColor: colors.surfaceRaised, borderColor: colors.softBorder }]}>
    <View style={[styles.fill, { width: `${safePercent(percent)}%`, backgroundColor: color ?? colors.positive }]} />
    {marker !== undefined && Number.isFinite(marker) ? <View style={[styles.marker, { backgroundColor: colors.text,
      left: `${safePercent(marker)}%`, transform: [{ translateX: -1 }] }]} /> : null}
  </View>;
}

export function ChartProgress({ percent, color, label, valueText }: {
  percent: number; color?: string; label: string; valueText: string;
}) {
  const { colors } = useAppTheme();
  return <View accessible accessibilityRole="progressbar" accessibilityLabel={label}
    accessibilityValue={{ min: 0, max: 100, now: Math.round(safePercent(percent)), text: valueText }} style={styles.group}>
    <Text style={[typography.caption, { color: colors.muted }]}>{label} · {valueText}</Text>
    <ChartTrack percent={percent} color={color} />
  </View>;
}

const styles = StyleSheet.create({
  group: { gap: spacing.xs },
  track: { borderRadius: radius.round, height: 8, borderWidth: StyleSheet.hairlineWidth, justifyContent: 'center' },
  fill: { height: '100%', borderRadius: radius.round },
  marker: { position: 'absolute', width: 2, height: 12, borderRadius: 1 },
});

export function ChartTrackScale({ maximum, formatValue }: { maximum: number; formatValue: (value: number) => string }) {
  const { colors } = useAppTheme();
  if (!Number.isFinite(maximum) || maximum <= 0) return null;
  const labels = [0, maximum / 2, maximum];
  return <View style={stylesScale.axis}>
    {labels.map((value) => <Text key={value} style={[typography.caption, stylesScale.label, { color: colors.muted }]}>{formatValue(value)}</Text>)}
  </View>;
}

const stylesScale = StyleSheet.create({
  axis: { flexDirection: 'row', justifyContent: 'space-between', gap: spacing.xs },
  label: { flexShrink: 1 },
});
