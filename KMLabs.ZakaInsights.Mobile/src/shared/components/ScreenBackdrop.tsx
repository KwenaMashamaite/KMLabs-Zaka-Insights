import { useState } from 'react';
import { Image, LayoutChangeEvent, StyleSheet, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';

const backdrop = require('../../../assets/screen-backdrop-dark.png');
const imageAspectRatio = 940 / 1672;

export type ScreenBackdropMode = 'standard' | 'subtle' | 'home';

interface ScreenBackdropProps {
  mode?: ScreenBackdropMode;
}

export function ScreenBackdrop({ mode = 'subtle' }: ScreenBackdropProps) {
  const { colors, themeMode } = useAppTheme();
  const [size, setSize] = useState({ width: 0, height: 0 });

  const handleLayout = (event: LayoutChangeEvent) => {
    const { width, height } = event.nativeEvent.layout;
    setSize((previous) => previous.width === width && previous.height === height ? previous : { width, height });
  };

  const imageWidth = Math.max(size.width, size.height * imageAspectRatio);
  const imageHeight = imageWidth / imageAspectRatio;

  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      onLayout={handleLayout}
      pointerEvents="none"
      style={[styles.backdrop, { backgroundColor: colors.background }]}
    >
      {(themeMode === 'dark' || mode === 'home') && imageWidth > 0 ? (
        <>
          <Image
            resizeMode="cover"
            source={backdrop}
            style={{
              height: imageHeight,
              opacity: themeMode === 'light' ? 0.18 : 1,
              left: (size.width - imageWidth) / 2,
              position: 'absolute',
              top: 0,
              width: imageWidth,
            }}
          />
          {themeMode === 'dark' ? (
            <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.background, opacity: mode === 'subtle' ? 0.72 : 0.2 }]} />
          ) : null}
        </>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  backdrop: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    overflow: 'hidden',
  },
});
