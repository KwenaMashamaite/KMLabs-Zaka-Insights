import { ReactNode } from 'react';
import { StatusBar, View } from 'react-native';
import { ScreenFrame } from 'kmlabs.components.reactnative';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface AuthScreenLayoutProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
  children: ReactNode;
  footer?: ReactNode;
}

export function AuthScreenLayout({
  colors,
  styles,
  themeMode,
  children,
  footer,
}: AuthScreenLayoutProps) {
  return (
    <ScreenFrame edges={['top', 'right', 'bottom', 'left']} viewportStyle={styles.safeArea}
      chrome={<StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />} scrollProps={{ showsVerticalScrollIndicator: false, style: styles.screen }}
      scrollStyle={styles.scrollContent}
    >
      <View style={styles.body}>{children}</View>
      {footer ? <View style={styles.footer}>{footer}</View> : null}
    </ScreenFrame>
  );
}
