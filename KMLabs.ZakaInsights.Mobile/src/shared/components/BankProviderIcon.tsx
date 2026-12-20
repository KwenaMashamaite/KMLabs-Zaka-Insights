import { Image, StyleSheet, View } from 'react-native';
import type { ImageSourcePropType } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius } from '../../theme/layoutTokens';
import { bankProviderPresentation } from './bankProviderPresentation';
import { ControlIcon } from './ControlIcon';

const logoSources = {
  capitec: require('../../../assets/provider-icons/capitec.jpg'),
  discovery: require('../../../assets/provider-icons/discovery-bank.jpg'),
  standardbank: require('../../../assets/provider-icons/standard-bank.jpg'),
} satisfies Record<string, ImageSourcePropType>;

export function BankProviderIcon({ provider, size = 36 }: { provider?: string | null; size?: number }) {
  const { colors, themeMode } = useAppTheme();
  const { logo } = bankProviderPresentation(provider);
  const dark = themeMode === 'dark';

  // The provider is announced by the row. Keep the logo artwork untouched and put the depth on the frame.
  return (
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
      style={[styles.badge, {
        width: size, height: size,
        borderRadius: size < 28 ? 4 : radius.sm,
        borderBottomWidth: size < 28 ? 1 : 3,
        backgroundColor: colors.surfaceRaised,
        borderColor: colors.softBorder,
        borderTopColor: dark ? '#5A5855' : '#FFFFFF',
        borderBottomColor: dark ? '#080808' : '#B8B2AA',
      }]}>
      {logo ? <Image source={logoSources[logo]} resizeMode="contain" style={[styles.logo, { width: size * 26 / 36, height: size * 26 / 36 }]} />
        : <ControlIcon name="bank" color={colors.muted} size={Math.max(12, size / 2)} />}
    </View>
  );
}

const styles = StyleSheet.create({
  badge: {
    width: 36, height: 36, flexShrink: 0, alignItems: 'center', justifyContent: 'center',
    borderRadius: radius.sm, borderWidth: 1, borderBottomWidth: 3,
    shadowColor: '#000000', shadowOpacity: 0.22, shadowOffset: { width: 0, height: 2 },
    shadowRadius: 2, elevation: 2,
  },
  logo: { width: 26, height: 26 },
});
