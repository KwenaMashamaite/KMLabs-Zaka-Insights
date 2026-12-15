import { Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { spacing } from '../../../../theme/layoutTokens';

interface IntroHeaderProps {
  colors: AppColors;
  onSkip: () => void;
  disabled: boolean;
}

export function IntroHeader({ colors, onSkip, disabled }: IntroHeaderProps) {
  return (
    <View style={styles.header}>
      <View style={styles.brand}>
        <Image accessibilityElementsHidden importantForAccessibility="no" source={require('../../../../../assets/splash-icon.png')} style={styles.mark} />
        <Text style={[styles.name, { color: colors.text }]}>ZakaInsights</Text>
      </View>
      <Pressable accessibilityRole="button" accessibilityState={{ disabled }} disabled={disabled} onPress={onSkip} style={styles.skip}>
        <Text style={[styles.skipText, { color: colors.text }]}>Skip</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: spacing.screen },
  brand: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexShrink: 1 },
  mark: { height: 32, width: 32 },
  name: { fontSize: 16, fontWeight: '900', letterSpacing: -0.4, flexShrink: 1 },
  skip: { minHeight: 48, minWidth: 48, alignItems: 'center', justifyContent: 'center' },
  skipText: { fontSize: 14, fontWeight: '800' },
});
