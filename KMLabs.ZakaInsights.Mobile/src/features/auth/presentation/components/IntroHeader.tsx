import { Image, StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface IntroHeaderProps {
  colors: AppColors;
}

export function IntroHeader({ colors }: IntroHeaderProps) {
  return (
    <View style={styles.header}>
      <Image accessibilityElementsHidden importantForAccessibility="no" source={require('../../../../../assets/splash-icon.png')} style={styles.mark} />
      <Text style={[styles.name, { color: colors.text }]}>ZakaInsights</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  header: { minHeight: 48, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.screen },
  mark: { height: 32, width: 32 },
  name: { ...typography.contentHeading, flexShrink: 1 },
});
