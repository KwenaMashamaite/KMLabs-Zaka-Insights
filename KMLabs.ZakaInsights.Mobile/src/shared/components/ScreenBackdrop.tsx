import { useState } from 'react';
import { Image, LayoutChangeEvent, StyleSheet, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { appBackdrop, appBackdropAspectRatio } from '../../theme/appBackdrop';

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

  const imageWidth = Math.max(size.width, size.height * appBackdropAspectRatio);
  const imageHeight = imageWidth / appBackdropAspectRatio;

  const tintOpacity = themeMode === 'dark'
    ? mode === 'subtle' ? 0.72 : 0.2
    : mode === 'subtle' ? 0.6 : 0.38;

  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      onLayout={handleLayout}
      pointerEvents="none"
      style={[styles.backdrop, { backgroundColor: colors.background }]}
    >
      {size.width > 0 && size.height > 0 ? (
        <>
          <Image
            resizeMode="cover"
            source={appBackdrop[themeMode]}
            accessible={false}
            style={{
              height: imageHeight,
              left: (size.width - imageWidth) / 2,
              position: 'absolute',
              top: 0,
              width: imageWidth,
            }}
          />
          <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.background, opacity: tintOpacity }]} />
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
