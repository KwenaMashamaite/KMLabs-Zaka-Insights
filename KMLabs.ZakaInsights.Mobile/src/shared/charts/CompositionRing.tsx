import { StyleSheet, Text, View } from 'react-native';
import Svg, { Circle, G, Text as SvgText } from 'react-native-svg';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

interface CompositionSlice {
  key: string;
  label: string;
  fraction: number;
  color: string;
  value: string;
}

export function CompositionRing({ slices }: { slices: readonly CompositionSlice[] }) {
  const { colors } = useAppTheme();
  const positive = slices.filter(({ fraction }) => Number.isFinite(fraction) && fraction > 0);
  const circumference = 2 * Math.PI * 60;
  let drawn = 0;
  const plot = positive.map((item, index) => {
    const length = Math.max(0, Math.min(circumference - drawn, circumference * item.fraction));
    const location = drawn + length / 2;
    const angle = location / circumference * 2 * Math.PI - Math.PI / 2;
    const offset = -drawn;
    drawn += length;
    return { ...item, number: index + 1, length, offset, location, angle };
  });
  if (plot.every(({ length }) => length <= 0)) return <Text style={[typography.body, { color: colors.muted }]}>There are no positive values to plot.</Text>;
  return <View style={styles.stack}>
    <View style={styles.plate} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <Svg width={168} height={168} viewBox="0 0 168 168">
        <Circle cx={84} cy={84} r={60} fill="none" stroke={colors.softBorder} strokeWidth={18} />
        {plot.filter(({ length }) => length > 0).map(({ key, color, length, offset }) => <Circle key={key} cx={84} cy={84} r={60} fill="none" stroke={color}
          strokeWidth={18} strokeDasharray={length === circumference ? undefined : [length, circumference - length]}
          strokeDashoffset={offset} transform="rotate(-90 84 84)" />)}
        {plot.filter(({ length }) => length > 32).map(({ key, number, angle }) => {
          const x = 84 + 60 * Math.cos(angle);
          const y = 84 + 60 * Math.sin(angle);
          return <G key={'label-' + key}>
            <Circle cx={x} cy={y} r={8} fill={colors.surface} />
            <SvgText x={x} y={y + 4} textAnchor="middle" fontSize={10} fontWeight={800} fill={colors.text}>{number}</SvgText>
          </G>;
        })}
      </Svg>
    </View>
    {plot.map(({ key, number, label, color, value }) =>
      <View key={key} style={styles.row} accessible accessibilityLabel={label + ', ' + value}>
        <View style={[styles.swatch, { backgroundColor: color }]} />
        <Text style={[typography.caption, styles.label, { color: colors.text }]}>{number}. {label}</Text>
        <Text style={[typography.caption, { flexShrink: 1, color: colors.text }]}>{value}</Text>
      </View>)}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm }, plate: { alignItems: 'center' },
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.xs },
  swatch: { height: 10, width: 10, borderRadius: 2 }, label: { flexGrow: 1, flexShrink: 1 },
});
