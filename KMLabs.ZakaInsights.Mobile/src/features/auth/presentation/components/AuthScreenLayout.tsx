import { SuccessToastScope } from '../../../../shared/feedback/SuccessToastScope';
import { ReactNode } from 'react';
import { StatusBar, View } from 'react-native';
import { ScreenFrame } from 'kmlabs.components.reactnative';
import { ScreenBackdrop } from '../../../../shared/components/ScreenBackdrop';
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
    <SuccessToastScope><ScreenFrame edges={['top', 'right', 'bottom', 'left']} viewportStyle={styles.safeArea} keyboardBehavior="padding"
      backdrop={themeMode === 'light' ? <ScreenBackdrop /> : undefined}
      chrome={<StatusBar backgroundColor={themeMode === 'light' ? 'transparent' : colors.background}
        barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />}
      scrollProps={{ showsVerticalScrollIndicator: false, style: [styles.screen, themeMode === 'light' && { backgroundColor: 'transparent' }] }}
      scrollStyle={styles.scrollContent}
    >
      <View style={styles.body}>{children}</View>
      {footer ? <View style={styles.footer}>{footer}</View> : null}
    </ScreenFrame></SuccessToastScope>
  );
}
