import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius } from '../../theme/layoutTokens';
import { bankProviderPresentation } from './bankProviderPresentation';
import { ControlIcon } from './ControlIcon';

export function BankProviderIcon({ provider }: { provider?: string | null }) {
  const { colors } = useAppTheme();
  const { monogram, color } = bankProviderPresentation(provider);

  // The row's text or accessibility hint announces the provider; this badge is decorative.
  return (
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
      style={[styles.badge, { backgroundColor: color ?? colors.surfaceRaised }]}>
      {monogram ? <Text allowFontScaling={false} style={styles.monogram}>{monogram}</Text>
        : <ControlIcon name="bank" color={colors.muted} size={18} />}
    </View>
  );
}

const styles = StyleSheet.create({
  badge: { width: 36, height: 36, flexShrink: 0, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm },
  monogram: { color: '#FFFFFF', fontSize: 15, fontWeight: '800' },
});
