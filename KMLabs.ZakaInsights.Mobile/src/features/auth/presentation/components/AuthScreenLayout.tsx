import { ReactNode } from 'react';
import { Pressable, StatusBar, Text, View } from 'react-native';
import { ScreenFrame } from 'kmlabs.components.reactnative';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface AuthScreenLayoutProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
  onBack?: () => void;
  headerRight?: ReactNode;
  showHeader?: boolean;
  children: ReactNode;
  footer?: ReactNode;
}

export function AuthScreenLayout({
  colors,
  styles,
  themeMode,
  onBack,
  headerRight,
  showHeader = true,
  children,
  footer,
}: AuthScreenLayoutProps) {
  return (
    <ScreenFrame edges={['top', 'right', 'bottom', 'left']} viewportStyle={styles.safeArea}
      chrome={<StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />} scrollProps={{ showsVerticalScrollIndicator: false, style: styles.screen }}
      scrollStyle={styles.scrollContent}
    >
          {showHeader ? (
            <View style={styles.header}>
              <View style={styles.headerSide}>
                {onBack ? (
                  <Pressable
                    accessibilityLabel="Go back"
                    accessibilityRole="button"
                    onPress={onBack}
                    style={styles.headerButton}
                  >
                    <Text style={styles.headerButtonText}>{'<'}</Text>
                  </Pressable>
                ) : null}
              </View>
              <View style={styles.headerSide}>{headerRight ?? null}</View>
            </View>
          ) : null}
          <View style={styles.body}>{children}</View>
          {footer ? <View style={styles.footer}>{footer}</View> : null}
    </ScreenFrame>
  );
}
