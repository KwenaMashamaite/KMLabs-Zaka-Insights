import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { ringParts, type BreakdownRow } from '../../viewmodels/budgetBreakdownPresentation';
import { formatCurrency } from '../../viewmodels/budgetFormatting';
import { BudgetItemIcon } from './BudgetItemIcon';

interface BudgetBreakdownRingProps {
  label: string;
  total: number;
  rows: readonly BreakdownRow[];
  value: 'amount' | 'target';
  size: number;
  icon?: AppArtworkName;
}

const radius = 40;
const circumference = 2 * Math.PI * radius;

export function BudgetBreakdownRing({ label, total, rows, value, size, icon }: BudgetBreakdownRingProps) {
  const { colors } = useAppTheme();
  const { fontScale } = useWindowDimensions();
  const parts = ringParts(rows, value, total);
  const showCenter = fontScale <= 1.25;
  const center = (
    <View style={styles.total}>
      {icon && showCenter ? <AppArtwork name={icon} size={32} /> : null}
      <Text style={[typography.caption, { color: colors.muted, textAlign: 'center' }]}>{label}</Text>
      <Text adjustsFontSizeToFit={showCenter} numberOfLines={showCenter ? 1 : undefined}
        minimumFontScale={0.8} style={[size >= 200 ? typography.contentHeading : typography.compactLabel, styles.amount, { color: colors.text }]}>
        {formatCurrency(total)}
      </Text>
    </View>
  );

  return (
    <View accessible accessibilityLabel={`${label}, ${formatCurrency(total)}`} style={styles.ring}>
      <View style={{ width: size, height: size, alignItems: 'center', justifyContent: 'center' }}>
        <Svg width={size} height={size} viewBox="0 0 100 100" accessible={false} style={StyleSheet.absoluteFill}>
          <Circle cx={50} cy={50} r={radius} fill="none" stroke={colors.softBorder} strokeWidth={16} />
          {parts.map(({ key, color, fraction, start }) => {
            const arc = circumference * fraction;
            const gap = parts.length > 1 ? Math.min(1.6, arc * 0.25) : 0;
            return <Circle key={key} cx={50} cy={50} r={radius} fill="none" stroke={color} strokeWidth={16}
              strokeDasharray={parts.length === 1 ? undefined : [arc - gap, circumference - arc + gap]}
              transform={`rotate(${start * 360 - 90} 50 50)`} />;
          })}
        </Svg>
        {icon ? parts.filter((part) => part.icon && part.fraction >= 0.05).map((part) => {
          const angle = 2 * Math.PI * (part.start + part.fraction / 2) - Math.PI / 2;
          const imageSize = Math.round(size * 0.112);
          const x = size * (0.5 + 0.4 * Math.cos(angle)) - imageSize / 2;
          const y = size * (0.5 + 0.4 * Math.sin(angle)) - imageSize / 2;
          return <View key={part.key} pointerEvents="none" style={{ position: 'absolute', left: x, top: y }}>
            <BudgetItemIcon icon={part.icon} size={imageSize} />
          </View>;
        }) : null}
        {showCenter ? <View style={{ width: size * 0.62 }}>{center}</View> : null}
      </View>
      {!showCenter ? center : null}
    </View>
  );
}

const styles = StyleSheet.create({
  ring: { alignItems: 'center', gap: spacing.xs },
  total: { alignItems: 'center', gap: spacing.xs },
  amount: { fontVariant: ['tabular-nums'], textAlign: 'center' },
});
