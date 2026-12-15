import { Image, StyleSheet, View } from 'react-native';
import Svg, { Defs, LinearGradient, Rect, Stop } from 'react-native-svg';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';

interface StartupWelcomeBackdropProps {
  colors: AppColors;
  themeMode: ThemeMode;
  height: number;
  width: number;
}

export function StartupWelcomeBackdrop({ colors, themeMode, height, width }: StartupWelcomeBackdropProps) {
  const imageHeight = Math.max(height, width * 1672 / 940);

  return (
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" pointerEvents="none" style={[styles.backdrop, { height }]}>
      <Image
        source={require('../../../../../assets/screen-backdrop-dark.png')}
        resizeMode="cover"
        style={{ position: 'absolute', top: 0, left: 0, width, height: imageHeight }}
      />
      {themeMode === 'light' ? (
        <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.background, opacity: 0.68 }]} />
      ) : null}
      <Svg height="48%" width="100%" style={styles.fade}>
        <Defs>
          <LinearGradient id="fade" x1="0" y1="0" x2="0" y2="1">
            <Stop offset="0" stopColor={colors.background} stopOpacity="0" />
            <Stop offset="1" stopColor={colors.background} stopOpacity="1" />
          </LinearGradient>
        </Defs>
        <Rect width="100%" height="100%" fill="url(#fade)" />
      </Svg>
    </View>
  );
}

const styles = StyleSheet.create({
  backdrop: { position: 'absolute', top: 0, left: 0, right: 0, overflow: 'hidden' },
  fade: { position: 'absolute', bottom: 0, left: 0 },
});
