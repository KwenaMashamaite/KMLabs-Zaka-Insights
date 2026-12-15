import { Image, StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface StartupBrandProps {
  colors: AppColors;
  compact?: boolean;
}

export function StartupBrand({ colors, compact = false }: StartupBrandProps) {
  return (
    <View style={[styles.brand, compact ? styles.compact : styles.centered]}>
      <Image
        accessibilityElementsHidden
        importantForAccessibility="no"
        resizeMode="contain"
        source={require('../../../../../assets/splash-icon.png')}
        style={compact ? styles.smallMark : styles.mark}
      />
      <Text style={[compact ? styles.smallName : styles.name, { color: colors.text }]}>ZakaInsights</Text>
      {!compact ? <Text style={[styles.caption, { color: colors.muted }]}>Your money. Clearer.</Text> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  brand: { gap: spacing.xs },
  compact: { alignItems: 'flex-start' },
  centered: { alignItems: 'center' },
  mark: { height: 108, width: 108 },
  smallMark: { height: 44, width: 44 },
  name: { ...typography.subtitle },
  smallName: { ...typography.contentHeading },
  caption: { ...typography.caption, marginTop: spacing.xs },
});
