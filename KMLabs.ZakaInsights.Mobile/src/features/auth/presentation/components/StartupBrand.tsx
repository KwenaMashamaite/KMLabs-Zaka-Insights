import { StyleSheet, Text, View } from 'react-native';
import { BrandLockup } from '../../../../shared/components/BrandLockup';
import type { AppColors } from '../../../../theme/appTheme';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface StartupBrandProps {
  colors: AppColors;
  compact?: boolean;
}

export function StartupBrand({ colors, compact = false }: StartupBrandProps) {
  if (compact) {
    return <BrandLockup markSize={44} isHeading={false} />;
  }
  return (
    <View style={styles.centered}>
      <BrandLockup markSize={108} stacked isHeading={false} />
      <Text style={[styles.caption, { color: colors.muted }]}>Your money. Clearer.</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  centered: { alignItems: 'center', gap: spacing.sm },
  caption: { ...typography.caption, textAlign: 'center' },
});
