import { Image, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

export function BrandLockup() {
  const { colors } = useAppTheme();
  return (
    <View style={styles.lockup}>
      <Image accessibilityElementsHidden importantForAccessibility="no" resizeMode="contain"
        source={require('../../../assets/splash-icon.png')} style={styles.mark} />
      <Text accessibilityRole="header" style={[styles.name, { color: colors.text }]}>ZakaInsights</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  lockup: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexGrow: 1, flexShrink: 1 },
  mark: { width: 34, height: 34, flexShrink: 0 },
  name: { ...typography.contentHeading, flexShrink: 1 },
});
