import { StyleSheet, Text, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { formatMoney } from '../../viewmodels/transactionFormatting';

interface CategoryBreakdownItem {
  name: string;
  amount: number;
  percentage: number;
}

export function DerivedCategoryBreakdownChart({ items, mode }: { items: CategoryBreakdownItem[]; mode: 'bars' | 'pie' }) {
  const { colors } = useAppTheme();
  const palette = [colors.informationText, colors.positive, colors.muted, colors.border, colors.text];
  const slices = items.filter((item) => item.percentage > 0);
  const circumference = 2 * Math.PI * 43;
  let used = 0;

  return (
    <View style={styles.stack}>
      {mode === 'pie' && slices.length > 0 ? (
        <Panel style={styles.pie}>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <Svg width={124} height={124} viewBox="0 0 124 124">
              <Circle cx={62} cy={62} r={43} fill="none" stroke={colors.softBorder} strokeWidth={22} />
              {slices.map((item, index) => {
                const offset = used;
                const length = Math.min(circumference - used, circumference * item.percentage);
                used += length;
                return <Circle key={item.name} cx={62} cy={62} r={43} fill="none"
                  stroke={palette[index % palette.length]} strokeWidth={22}
                  strokeDasharray={length < circumference ? [length, circumference - length] : undefined}
                  strokeDashoffset={-offset} transform="rotate(-90 62 62)" />;
              })}
            </Svg>
          </View>
          <View style={styles.legend}>
            {slices.map((item, index) => (
              <View key={item.name} accessible accessibilityLabel={item.name + ', ' + Math.round(item.percentage * 100) + '%'}
                style={styles.legendRow}>
                <View style={[styles.swatch, { backgroundColor: palette[index % palette.length] }]} />
                <Text style={[typography.caption, styles.legendText, { color: colors.text }]}>{item.name}</Text>
              </View>
            ))}
          </View>
        </Panel>
      ) : mode === 'pie' ? (
        <Text style={[typography.body, { color: colors.muted }]}>There are no amounts to plot for this period.</Text>
      ) : null}
      {items.map((item) => (
        <Panel key={item.name} style={styles.barCard}>
          <View style={styles.barHeading}>
            <Text style={[styles.name, { color: colors.text }]}>{item.name}</Text>
            <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
          </View>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
            style={[styles.track, { backgroundColor: colors.softBorder }]}>
            <View style={[styles.fill, { backgroundColor: colors.informationText, width: `${item.percentage * 100}%` }]} />
          </View>
        </Panel>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  pie: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.md },
  legend: { flexGrow: 1, flexShrink: 1, flexBasis: 100, gap: spacing.sm },
  legendRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  legendText: { flexShrink: 1 },
  swatch: { width: 10, height: 10, borderRadius: radius.round },
  barCard: { gap: spacing.sm },
  barHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.sm },
  name: { ...typography.body, flexGrow: 1, flexShrink: 1, fontWeight: '700' },
  amount: { ...typography.body, fontWeight: '800' },
  track: { height: 5, borderRadius: radius.round, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radius.round },
});
