import { StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { spacing } from '../../../../theme/layoutTokens';
import { StartupBrand } from './StartupBrand';

export function StartupProgress({ colors }: { colors: AppColors }) {
  return (
    <View style={styles.container}>
      <View style={styles.center}>
        <StartupBrand colors={colors} />
      </View>
      <View accessibilityLiveRegion="polite" style={styles.progress}>
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.dots}>
          {[0, 1, 2].map((dot) => (
            <View key={dot} style={[styles.dot, { backgroundColor: dot === 2 ? colors.muted : colors.offset }]} />
          ))}
        </View>
        <Text style={[styles.caption, { color: colors.muted }]}>Getting things ready</Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, paddingHorizontal: spacing.screen, paddingBottom: spacing.xxl },
  center: { flex: 1, alignItems: 'center', justifyContent: 'center' },
  progress: { alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.lg },
  dots: { flexDirection: 'row', gap: spacing.sm },
  dot: { borderRadius: 4, height: 6, width: 6 },
  caption: { fontSize: 12 },
});
