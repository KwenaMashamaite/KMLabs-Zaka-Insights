import { Animated, StyleSheet, View } from 'react-native';
import { Panel } from '../components/Panel';
import { usePulseOpacity } from '../motion/usePulseOpacity';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing } from '../../theme/layoutTokens';

interface LoadingSkeletonProps {
  label: string;
  rows?: number;
}

export function LoadingSkeleton({ label, rows = 5 }: LoadingSkeletonProps) {
  const { colors } = useAppTheme();
  const opacity = usePulseOpacity();
  const placeholder = { backgroundColor: colors.surfaceRaised };

  return (
    <View accessibilityLabel={label} accessibilityRole="progressbar" accessibilityState={{ busy: true }} style={styles.list}>
      {Array.from({ length: rows }, (_, index) => (
        <Panel key={index} style={styles.panel}>
          <Animated.View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
            style={[styles.row, { opacity }]}>
            <View style={[styles.icon, placeholder]} />
            <View style={styles.lines}>
              <View style={[styles.line, styles.long, placeholder]} />
              <View style={[styles.line, styles.short, placeholder]} />
            </View>
            <View style={[styles.amount, placeholder]} />
          </Animated.View>
        </Panel>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  panel: { padding: spacing.md },
  row: { alignItems: 'center', flexDirection: 'row', gap: spacing.md },
  icon: { borderRadius: radius.sm, height: 34, width: 34 },
  lines: { flex: 1, gap: spacing.sm },
  line: { borderRadius: radius.round, height: 6 },
  long: { width: '75%' },
  short: { width: '48%' },
  amount: { borderRadius: radius.round, height: 6, width: 42 },
});