import { Image, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

interface BrandLockupProps {
  markSize?: number;
  stacked?: boolean;
  nameVariant?: 'default' | 'prominent';
  isHeading?: boolean;
}

export function BrandLockup({ markSize = 34, stacked = false, isHeading = true, nameVariant = 'default' }: BrandLockupProps = {}) {
  const { colors } = useAppTheme();
  return (
    <View style={[styles.lockup, stacked && styles.stacked]}>
      <Image accessibilityElementsHidden importantForAccessibility="no" resizeMode="contain"
        source={require('../../../assets/splash-icon.png')} style={[styles.mark, { width: markSize, height: markSize }]} />
      <Text accessibilityRole={isHeading ? "header" : undefined} style={[styles.name, stacked && styles.stackedName,
        nameVariant === 'prominent' && typography.sectionTitle, { color: colors.text }]}>ZakaInsights</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  lockup: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexShrink: 1 },
  stacked: { flexDirection: 'column', gap: spacing.xs },
  mark: { flexShrink: 0 },
  name: { ...typography.contentHeading, flexShrink: 1 },
  stackedName: { ...typography.subtitle, textAlign: 'center' },
});
