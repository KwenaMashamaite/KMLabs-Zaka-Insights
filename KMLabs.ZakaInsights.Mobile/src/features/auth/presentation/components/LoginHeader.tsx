import { Image, Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';

interface LoginHeaderProps {
  colors: AppColors;
  onBack: () => void;
  disabled?: boolean;
}

export function LoginHeader({ colors, onBack, disabled = false }: LoginHeaderProps) {
  return (
    <View style={styles.header}>
      <Pressable
        accessibilityLabel="Go back"
        accessibilityRole="button"
        accessibilityState={{ disabled }}
        disabled={disabled}
        onPress={onBack}
        style={({ pressed }) => [
          styles.back,
          { backgroundColor: colors.surface, borderColor: colors.softBorder },
          pressed && styles.pressed,
        ]}
      >
        <Svg height={20} width={20} viewBox="0 0 24 24">
          <Path d="M19 12H5m6-6-6 6 6 6" fill="none" stroke={colors.text} strokeWidth={2} strokeLinecap="round" strokeLinejoin="round" />
        </Svg>
      </Pressable>
      <Image
        accessibilityElementsHidden
        importantForAccessibility="no"
        resizeMode="contain"
        source={require('../../../../../assets/splash-icon.png')}
        style={styles.logo}
      />
      <Text style={[styles.brand, { color: colors.text }]}>ZakaInsights</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  header: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, marginBottom: spacing.xl },
  back: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, height: 44, justifyContent: 'center', width: 44 },
  logo: { height: 30, width: 30 },
  brand: { fontSize: 17, fontWeight: '900', letterSpacing: -0.4 },
  pressed: { opacity: 0.75 },
});
