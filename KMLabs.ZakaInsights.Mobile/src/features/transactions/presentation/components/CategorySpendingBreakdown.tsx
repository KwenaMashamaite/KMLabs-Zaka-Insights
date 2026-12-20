import { Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Circle, Path } from 'react-native-svg';
import { ChartTrack } from '../../../../shared/charts/ChartTrack';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { CategorySpendingItem } from '../../viewmodels/derivedCategoryData';
import { formatMoney } from '../../viewmodels/transactionFormatting';

const modes = [{ value: 'bars', label: 'Bar chart' }, { value: 'pie', label: 'Donut chart' }] as const;
type ChartMode = typeof modes[number]['value'];

const chartColors = {
  dark: ['#e7c49c', '#62c4a7', '#a6afe8', '#df9db4', '#b0cb83', '#89c8df', '#c9a3de', '#d88f78', '#76b6b3', '#d8cb79', '#989dc9', '#c9beb0'],
  light: ['#977346', '#34836e', '#656eb1', '#a35c76', '#6c843f', '#3d829c', '#8863a5', '#ac5c47', '#4d8582', '#8d792b', '#7378a0', '#746a60'],
} as const;

const ringLength = 2 * Math.PI * 70;
const percent = (value: number) => value.toLocaleString('en-ZA', { style: 'percent', maximumFractionDigits: 1 });

export function CategorySpendingBreakdown({ items, total, mode, onModeChange, totalLabel = 'Total' }: {
  items: readonly CategorySpendingItem[];
  total: number;
  totalLabel?: string;
  mode: ChartMode;
  onModeChange: (mode: ChartMode) => void;
}) {
  const { colors, themeMode } = useAppTheme();
  const palette = chartColors[themeMode];
  let offset = 0;
  return (
    <Panel style={styles.panel}>
      <View style={styles.header}>
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.heading, { color: colors.text }]}>Share of spending</Text>
        {items.length > 0 ? <View accessibilityRole="radiogroup" accessibilityLabel="Breakdown chart"
          style={[styles.toggle, { borderColor: colors.softBorder, backgroundColor: colors.surface }]}>
          {modes.map(({ value, label }) => {
            const selected = mode === value;
            return <Pressable key={value} accessibilityRole="radio" accessibilityLabel={label} accessibilityState={{ checked: selected }}
              onPress={() => onModeChange(value)}
              style={({ pressed }) => [styles.button, selected && { backgroundColor: colors.tabSelectedSurface, borderColor: colors.feedback.info.border }, pressed && styles.pressed]}>
              <Svg width={21} height={21} viewBox="0 0 24 24" accessible={false} importantForAccessibility="no">
                <Path fill={selected ? colors.tabSelectedIcon : colors.muted} d={value === 'bars'
                  ? 'M2 14h4v8H2zM10 5h4v17h-4zM18 10h4v12h-4z'
                  : 'M11 2a10 10 0 1 0 11 11H11zM13 2v9h9a10 10 0 0 0-9-9z'} />
              </Svg>
            </Pressable>;
          })}
        </View> : null}
      </View>
      {items.length === 0 ? <Text style={[typography.body, { color: colors.muted }]}>No money went out in this category for the selected period.</Text> : null}
      {items.length > 0 && mode === 'pie' ? <View style={styles.ring}>
        <Svg width="100%" height="100%" viewBox="0 0 172 172" accessible={false} importantForAccessibility="no">
          {items.map((item, index) => {
            const length = item.percentage * ringLength;
            const gap = items.length > 1 ? Math.min(2, length * 0.2) : 0;
            const start = offset;
            offset += length;
            return <Circle key={item.key} cx={86} cy={86} r={70} fill="none" strokeWidth={25}
              stroke={palette[index % palette.length]} transform="rotate(-90 86 86)"
              strokeDasharray={items.length > 1 ? [length - gap, ringLength - length + gap] : undefined}
              strokeDashoffset={-start} />;
          })}
        </Svg>
        <View pointerEvents="none" style={styles.ringCentre}>
          <Text style={[typography.caption, { color: colors.muted, textAlign: 'center' }]}>{totalLabel}</Text>
          <Text adjustsFontSizeToFit numberOfLines={1} style={[styles.ringAmount, { color: colors.text }]}>{formatMoney(total)}</Text>
        </View>
      </View> : null}
      {items.map((item, index) => (
        <View key={item.key} style={[styles.item, { borderColor: colors.softBorder }]}>
          <View style={styles.row}>
            {mode === 'pie' ? <View accessible={false} style={[styles.swatch, { backgroundColor: palette[index % palette.length] }]} /> : null}
            <View style={styles.copy}>
              <Text style={[styles.name, { color: colors.text }]}>{item.name}</Text>
              {item.detail ? <Text style={[typography.caption, { color: colors.muted }]}>{item.detail}</Text> : null}
              {item.provider || item.cardLabel ? <View style={styles.provider}>
                {item.provider ? <BankProviderIcon provider={item.provider} size={20} /> : null}
                <Text style={[typography.caption, styles.providerLabel, { color: colors.muted }]}>
                  {item.provider ? [bankProviderPresentation(item.provider).label, item.cardLabel?.replace(/^Card /, '')].filter(Boolean).join(' · ')
                    : item.cardLabel}
                </Text>
              </View> : null}
            </View>
            <View style={styles.metrics}>
              <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
              <Text style={[typography.caption, { color: mode === 'pie' ? colors.muted : colors.informationText }]}>{percent(item.percentage)}</Text>
            </View>
          </View>
          {mode === 'bars' ? <ChartTrack color={colors.informationText} percent={item.percentage * 100} /> : null}
        </View>
      ))}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { gap: spacing.sm },
  header: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: spacing.sm },
  heading: { flexGrow: 1, flexShrink: 1 },
  toggle: { flexDirection: 'row', padding: 2, borderRadius: radius.md, borderWidth: 1 },
  button: { width: 44, height: 44, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm, borderColor: 'transparent', borderWidth: 1 },
  pressed: { opacity: 0.72 },
  ring: { alignSelf: 'center', width: '75%', maxWidth: 270, aspectRatio: 1, marginVertical: spacing.sm },
  ringCentre: { position: 'absolute', top: 0, bottom: 0, left: '19%', right: '19%', alignItems: 'stretch', justifyContent: 'center', gap: spacing.xs },
  ringAmount: { ...typography.contentHeading, fontVariant: ['tabular-nums'], textAlign: 'center' },
  item: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, gap: spacing.xs },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  provider: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  providerLabel: { flexShrink: 1 },
  name: { ...typography.body, fontWeight: '700' },
  metrics: { alignItems: 'flex-end', maxWidth: '48%', gap: spacing.xs },
  amount: { ...typography.body, fontWeight: '800', fontVariant: ['tabular-nums'], textAlign: 'right' },
  swatch: { width: 10, height: 10, borderRadius: 3 },
});
