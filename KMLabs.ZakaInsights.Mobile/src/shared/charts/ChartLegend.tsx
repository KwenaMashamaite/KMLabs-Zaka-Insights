import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';

export interface ChartSeriesKey {
  label: string;
  color: string;
  shape?: 'bar' | 'line' | 'dash' | 'dot' | 'outline' | 'dashedBar' | 'barDot' | 'outlineDot';
}

export function ChartLegend({ entries }: { entries: readonly ChartSeriesKey[] }) {
  const { colors } = useAppTheme();
  if (!entries.length) return null;
  return <View style={styles.legend}>
    {entries.map(({ label, color, shape }, index) => <View key={label + index} style={styles.key}>
      {shape === 'line' || shape === 'dash' ? <View accessible={false} style={[styles.line, { borderColor: color, borderStyle: shape === 'dash' ? 'dashed' : 'solid' }]} />
        : <View accessible={false} style={[styles.marker, {
          backgroundColor: shape === 'outline' || shape === 'dashedBar' || shape === 'outlineDot' ? 'transparent' : color,
          borderColor: color, borderWidth: shape === 'outline' || shape === 'dashedBar' || shape === 'outlineDot' ? 1.5 : 0,
          borderStyle: shape === 'dashedBar' ? 'dashed' : 'solid', borderRadius: shape === 'dot' ? radius.round : 2,
        }]}>
          {shape === 'barDot' || shape === 'outlineDot' ? <View style={[styles.dot, {
            backgroundColor: shape === 'barDot' ? colors.surface : color,
          }]} /> : null}
        </View>}
      <Text style={[typography.caption, styles.text, { color: colors.text }]}>{label}</Text>
    </View>)}
  </View>;
}

const styles = StyleSheet.create({
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.md },
  key: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minWidth: 0, flexShrink: 1 },
  marker: { height: 12, width: 12, alignItems: 'center', justifyContent: 'center' },
  dot: { height: 4, width: 4, borderRadius: 2 },
  line: { width: 15, borderTopWidth: 2 },
  text: { flexShrink: 1 },
});
